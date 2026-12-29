/* ============================================================
   RoboCam — app.js
   Scroll engine · showreel · cursor · film strip · form
   ============================================================ */
(function () {
    'use strict';

    var doc = document;
    var root = doc.documentElement;
    var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var finePointer = window.matchMedia('(pointer: fine)').matches;

    // cinematic one-pager: always start from the top
    if ('scrollRestoration' in history) { history.scrollRestoration = 'manual'; }

    var FA = '۰۱۲۳۴۵۶۷۸۹';
    function faDigits(v) { return String(v).replace(/[0-9]/g, function (d) { return FA[+d]; }); }
    function toEnDigits(v) { return String(v).replace(/[۰-۹]/g, function (d) { return String(FA.indexOf(d)); }); }
    function clamp(v, a, b) { return Math.min(b, Math.max(a, v)); }
    function $(sel, ctx) { return (ctx || doc).querySelector(sel); }
    function $$(sel, ctx) { return Array.prototype.slice.call((ctx || doc).querySelectorAll(sel)); }

    /* ---------- Preloader ---------- */
    function hidePreloader() { doc.body.classList.add('loaded'); }
    window.addEventListener('load', hidePreloader);
    setTimeout(hidePreloader, 2600); // safety net

    /* ---------- Toast ---------- */
    var toastEl = $('#toast');
    var toastTimer = null;
    function toast(msg) {
        if (!toastEl) return;
        toastEl.textContent = msg;
        toastEl.classList.add('is-visible');
        clearTimeout(toastTimer);
        toastTimer = setTimeout(function () { toastEl.classList.remove('is-visible'); }, 4000);
    }

    /* ---------- Header / progress / nav ---------- */
    var header = $('#site-header');
    var progress = $('#scroll-progress');
    var nav = $('#main-nav');
    var navToggle = $('#nav-toggle');
    var navOpen = false;
    var lastY = 0;

    function setNavOpen(open) {
        navOpen = open;
        nav.classList.toggle('is-open', navOpen);
        navToggle.setAttribute('aria-expanded', String(navOpen));
        doc.body.classList.toggle('nav-locked', navOpen);
    }

    if (navToggle) {
        navToggle.addEventListener('click', function () {
            setNavOpen(!navOpen);
        });
        $$('a', nav).forEach(function (a) {
            a.addEventListener('click', function () { setNavOpen(false); });
        });
        // close when tapping the empty overlay background
        nav.addEventListener('click', function (e) {
            if (e.target === nav) setNavOpen(false);
        });
        doc.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && navOpen) setNavOpen(false);
        });
    }

    function onChrome() {
        var y = window.scrollY || 0;
        if (header) {
            header.classList.toggle('is-scrolled', y > 30);
            if (y > lastY && y > 260 && !navOpen && (y - lastY) < 600) header.classList.add('is-hidden');
            else header.classList.remove('is-hidden');
        }
        if (progress) {
            var h = root.scrollHeight - window.innerHeight;
            progress.style.width = (h > 0 ? (y / h) * 100 : 0) + '%';
        }
        lastY = y;
    }

    /* ---------- Active nav link ---------- */
    (function () {
        var links = $$('.main-nav a');
        if (!links.length || !('IntersectionObserver' in window)) return;
        var map = {};
        links.forEach(function (a) {
            var id = (a.getAttribute('href') || '').replace('#', '');
            if (id) map[id] = a;
        });
        var io = new IntersectionObserver(function (entries) {
            entries.forEach(function (e) {
                if (!e.isIntersecting) return;
                links.forEach(function (a) { a.classList.remove('is-active'); });
                var link = map[e.target.id];
                if (link) link.classList.add('is-active');
            });
        }, { rootMargin: '-40% 0px -55% 0px' });
        Object.keys(map).forEach(function (id) {
            var sec = doc.getElementById(id);
            if (sec) io.observe(sec);
        });
    })();

    /* ---------- Reveal on scroll ---------- */
    (function () {
        var els = $$('[data-reveal]');
        if (!els.length) return;
        if (reduceMotion || !('IntersectionObserver' in window)) {
            els.forEach(function (el) { el.classList.add('is-in'); });
            return;
        }
        var io = new IntersectionObserver(function (entries) {
            entries.forEach(function (e) {
                if (e.isIntersecting) {
                    e.target.classList.add('is-in');
                    io.unobserve(e.target);
                }
            });
        }, { threshold: 0.12, rootMargin: '0px 0px -6% 0px' });
        els.forEach(function (el) { io.observe(el); });
    })();

    /* ---------- Showreel (scroll-scrubbed cinematic) ---------- */
    var scrollHandlers = [onChrome];
    var ticking = false;

    function requestTick() {
        if (ticking) return;
        ticking = true;
        requestAnimationFrame(function () {
            for (var i = 0; i < scrollHandlers.length; i++) {
                try { scrollHandlers[i](); }
                catch (err) { if (window.console && console.error) console.error('scroll handler', err); }
            }
            ticking = false;
        });
    }
    window.addEventListener('scroll', requestTick, { passive: true });

    (function initShowreel() {
        var showreel = $('[data-showreel]');
        if (!showreel) return;

        var scene = $('.showreel-scene', showreel);
        var rig = doc.getElementById('sr-rig');
        var head = doc.getElementById('sr-head');
        var cam = doc.getElementById('sr-cam');
        var panel = doc.getElementById('sr-panel');
        var flash = doc.getElementById('sr-flash');
        var timecode = $('#sr-timecode');
        var shotsEl = $('#sr-shots');
        var battEl = $('#sr-batt');
        var steps = $$('.sr-step', showreel);
        var railBtns = $$('.sr-rail button', showreel);

        var TOTAL_SHOTS = 24800;
        var lastStage = -1;
        var lastShot = -1;
        var lastFlash = 0;

        function pad5(n) { var s = String(n); while (s.length < 5) s = '0' + s; return s; }
        function pad2(n) { return (n < 10 ? '0' : '') + n; }
        function fmtTimecode(n) {
            var total = n * 10; // each frame ≈ 10 s of real time
            var h = Math.floor(total / 3600);
            var m = Math.floor((total % 3600) / 60);
            var s = total % 60;
            var f = Math.floor((n * 3) % 24);
            return pad2(h) + ':' + pad2(m) + ':' + pad2(s) + ':' + pad2(f);
        }

        railBtns.forEach(function (btn) {
            btn.addEventListener('click', function () {
                var stage = +btn.getAttribute('data-goto');
                var tops = [0, 0, 0.18, 0.47, 0.74];
                var total = showreel.offsetHeight - window.innerHeight;
                window.scrollTo({
                    top: showreel.offsetTop + tops[stage] * total,
                    behavior: reduceMotion ? 'auto' : 'smooth'
                });
            });
        });

        scrollHandlers.push(function () {
            var rect = showreel.getBoundingClientRect();
            var total = showreel.offsetHeight - window.innerHeight;
            if (total <= 0) return;
            var p = clamp(-rect.top / total, 0, 1);

            if (rig) {
                var rise = clamp((0.17 - p) / 0.17, 0, 1); // 1 before section → 0 when mounted
                rig.style.transform = 'translateY(' + (rise * 240).toFixed(1) + 'px)';
            }
            if (head) {
                var cal = clamp((p - 0.17) / 0.26, 0, 1);
                var angle = p >= 0.72 ? 0 : Math.sin(cal * Math.PI * 2) * 13;
                head.style.transform = 'rotate(' + angle.toFixed(2) + 'deg)';
            }
            if (panel) {
                var pa = 2 - clamp((p - 0.3) / 0.2, 0, 1) * 8;
                panel.style.transform = 'rotate(' + pa.toFixed(2) + 'deg)';
            }
            if (cam) {
                var tilt = Math.sin(p * Math.PI) * -2.6;
                cam.style.transform = 'rotate(' + tilt.toFixed(2) + 'deg)';
            }

            scene.classList.toggle('night', p > 0.46);

            var stage = p < 0.17 ? 1 : p < 0.44 ? 2 : p < 0.72 ? 3 : 4;
            if (stage !== lastStage) {
                lastStage = stage;
                steps.forEach(function (s) {
                    s.classList.toggle('is-active', +s.getAttribute('data-stage') === stage);
                });
                railBtns.forEach(function (b) {
                    b.classList.toggle('is-on', +b.getAttribute('data-goto') === stage);
                });
            }

            var shotCount = Math.round(TOTAL_SHOTS * clamp((p - 0.17) / 0.62, 0, 1));
            if (shotCount !== lastShot) {
                lastShot = shotCount;
                if (shotsEl) shotsEl.textContent = pad5(shotCount);
                if (timecode) timecode.textContent = fmtTimecode(shotCount);
                if (battEl) battEl.style.width = Math.round(82 - (shotCount / TOTAL_SHOTS) * 38) + '%';
                var now = Date.now();
                if (flash && now - lastFlash > 450) {   // ≤ ~2 flashes/sec (WCAG 2.3.1)
                    lastFlash = now;
                    flash.style.opacity = '0.9';
                    setTimeout(function () { flash.style.opacity = '0'; }, 110);
                }
            }
        });
    })();

    /* ---------- Hero: mouse parallax + scroll drift ---------- */
    (function () {
        var hero = $('.hero');
        var device = $('.hero-device');
        if (!hero || !device || !finePointer || reduceMotion) return;

        var mx = 0, my = 0, queued = false;
        hero.addEventListener('mousemove', function (e) {
            var r = hero.getBoundingClientRect();
            mx = (e.clientX - r.left) / r.width - 0.5;
            my = (e.clientY - r.top) / r.height - 0.5;
            if (!queued) {
                queued = true;
                requestAnimationFrame(apply);
            }
        });
        function apply() {
            queued = false;
            var sy = clamp(window.scrollY, 0, window.innerHeight) * 0.08;
            device.style.transform =
                'translate3d(' + (mx * 12).toFixed(1) + 'px, ' + (my * 10 + sy).toFixed(1) + 'px, 0)' +
                ' rotate(' + (mx * 1.6).toFixed(2) + 'deg)';
        }
    })();

    /* ---------- Custom cursor ---------- */
    (function () {
        var dot = $('#cursor');
        var ring = $('#cursor-ring');
        if (!dot || !ring || !finePointer || reduceMotion) return;

        var mx = -100, my = -100, rx = -100, ry = -100;
        doc.addEventListener('mousemove', function (e) {
            mx = e.clientX; my = e.clientY;
            dot.style.transform = 'translate(' + mx + 'px,' + my + 'px)';
        }, { passive: true });

        (function loop() {
            rx += (mx - rx) * 0.16;
            ry += (my - ry) * 0.16;
            ring.style.transform = 'translate(' + rx.toFixed(1) + 'px,' + ry.toFixed(1) + 'px)';
            requestAnimationFrame(loop);
        })();

        doc.addEventListener('mouseover', function (e) {
            if (e.target.closest('a, button, input, select, textarea, summary, .frame')) {
                ring.classList.add('is-active');
            }
        });
        doc.addEventListener('mouseout', function (e) {
            if (e.target.closest('a, button, input, select, textarea, summary, .frame')) {
                ring.classList.remove('is-active');
            }
        });
    })();

    /* ---------- Film strip: drag, keys, shutter flashes ---------- */
    (function () {
        var track = $('#film-track');
        if (!track) return;

        var isDown = false, startX = 0, startLeft = 0;

        track.addEventListener('pointerdown', function (e) {
            isDown = true;
            startX = e.clientX;
            startLeft = track.scrollLeft;
            track.classList.add('is-dragging');
        });
        window.addEventListener('pointermove', function (e) {
            if (!isDown) return;
            track.scrollLeft = startLeft - (e.clientX - startX);
        });
        window.addEventListener('pointerup', function () {
            isDown = false;
            track.classList.remove('is-dragging');
        });

        track.addEventListener('keydown', function (e) {
            if (e.key === 'ArrowLeft') { track.scrollLeft -= 340; e.preventDefault(); }
            if (e.key === 'ArrowRight') { track.scrollLeft += 340; e.preventDefault(); }
        });

        if ('IntersectionObserver' in window && !reduceMotion) {
            var frames = $$('.frame', track);
            var io = new IntersectionObserver(function (entries) {
                entries.forEach(function (en) {
                    if (!en.isIntersecting) return;
                    var f = en.target;
                    f.classList.remove('is-shot');
                    void f.offsetWidth; // restart CSS animation
                    f.classList.add('is-shot');
                });
            }, { rootMargin: '0px -46% 0px -46%' });
            frames.forEach(function (f) { io.observe(f); });
        }
    })();

    /* ---------- FAQ: open one at a time ---------- */
    (function () {
        var items = $$('.faq-item');
        items.forEach(function (d) {
            d.addEventListener('toggle', function () {
                if (!d.open) return;
                items.forEach(function (o) { if (o !== d) o.open = false; });
            });
        });
    })();

    /* ---------- Quote form ---------- */
    (function () {
        var form = $('#quote-form');
        if (!form) return;

        form.noValidate = true; // custom inline validation (server still validates)
        var submitBtn = $('#quote-submit');
        var status = $('#quote-status');

        var fields = [
            {
                input: $('#FullName'),
                error: $('#err-FullName'),
                validate: function (v) {
                    return v.trim().length >= 3 ? '' : 'نام و نام خانوادگی را کامل وارد کنید.';
                }
            },
            {
                input: $('#Phone'),
                error: $('#err-Phone'),
                validate: function (v) {
                    var d = toEnDigits(v).replace(/[\s-]/g, '');
                    return /^0\d{10}$/.test(d) ? '' : 'شماره تماس باید ۱۱ رقم و با ۰ شروع شود؛ مثل ۰۹۱۲۳۴۵۶۷۸۹.';
                }
            }
        ];

        fields.forEach(function (f) {
            if (!f.input) return;
            f.input.addEventListener('blur', function () { check(f); });
            f.input.addEventListener('input', function () {
                if (f.input.getAttribute('aria-invalid') === 'true') check(f); // re-validate while recovering
            });
        });

        function check(f) {
            if (!f.input || !f.error) return true;
            var msg = f.validate(f.input.value || '');
            f.error.textContent = msg;
            f.input.classList.toggle('is-invalid', !!msg);
            if (msg) {
                f.input.setAttribute('aria-invalid', 'true');
            } else {
                f.input.removeAttribute('aria-invalid');
            }
            return !msg;
        }

        form.addEventListener('submit', function (e) {
            e.preventDefault();
            if (!status || !submitBtn) return;

            var allOk = true;
            var firstBad = null;
            fields.forEach(function (f) {
                var ok = check(f);
                if (!ok && !firstBad) firstBad = f.input;
                allOk = allOk && ok;
            });

            if (!allOk) {
                status.classList.add('is-error');
                status.textContent = 'لطفاً خطاهای مشخص‌شده را برطرف کنید.';
                if (firstBad) firstBad.focus();
                return;
            }

            status.classList.remove('is-error');
            status.textContent = 'در حال ارسال درخواست…';
            submitBtn.disabled = true;

            fetch(form.getAttribute('action'), {
                method: 'POST',
                body: new FormData(form)
            })
                .then(function (r) { return r.json(); })
                .then(function (data) {
                    submitBtn.disabled = false;
                    if (data && data.ok) {
                        status.textContent = 'درخواست شما ثبت شد. به‌زودی با شما تماس می‌گیریم.';
                        form.reset();
                        toast('درخواست مشاوره‌ی شما با موفقیت ثبت شد.');
                    } else {
                        var msgs = (data && data.errors && data.errors.length) ? data.errors.join(' ') : 'ارسال با خطا مواجه شد؛ لطفاً دوباره تلاش کنید.';
                        status.classList.add('is-error');
                        status.textContent = msgs;
                    }
                })
                .catch(function () {
                    submitBtn.disabled = false;
                    status.classList.add('is-error');
                    status.textContent = 'ارتباط برقرار نشد؛ لطفاً اتصال اینترنت را بررسی کنید یا تلفنی تماس بگیرید.';
                });
        });
    })();

    /* ---------- Back to top ---------- */
    (function () {
        var btn = $('#back-top');
        if (!btn) return;
        scrollHandlers.push(function () {
            btn.classList.toggle('is-visible', window.scrollY > 700);
        });
        btn.addEventListener('click', function () {
            window.scrollTo({ top: 0, behavior: reduceMotion ? 'auto' : 'smooth' });
        });
    })();

    /* ---------- Split-word reveal ---------- */
    (function () {
        var els = $$('[data-split]');
        if (!els.length) return;

        function splitNode(node) {
            var children = Array.prototype.slice.call(node.childNodes);
            children.forEach(function (child) {
                if (child.nodeType === 3) {
                    var frag = doc.createDocumentFragment();
                    var parts = child.nodeValue.split(/(\s+)/);
                    parts.forEach(function (part) {
                        if (!part) return;
                        if (/^\s+$/.test(part)) { frag.appendChild(doc.createTextNode(part)); return; }
                        var span = doc.createElement('span');
                        span.className = 'w';
                        span.textContent = part;
                        frag.appendChild(span);
                    });
                    node.replaceChild(frag, child);
                } else if (child.nodeType === 1) {
                    splitNode(child); // walk accent spans, keep their class
                }
            });
        }

        els.forEach(function (el) {
            splitNode(el);
            $$('span.w', el).forEach(function (s, i) {
                s.style.setProperty('--wd', (i * 55) + 'ms');
            });
            el.classList.add('is-split');
        });

        if (reduceMotion || !('IntersectionObserver' in window)) {
            els.forEach(function (el) { el.classList.add('is-in-split'); });
            return;
        }
        var io = new IntersectionObserver(function (entries) {
            entries.forEach(function (e) {
                if (e.isIntersecting) {
                    e.target.classList.add('is-in-split');
                    io.unobserve(e.target);
                }
            });
        }, { threshold: 0.25 });
        els.forEach(function (el) { io.observe(el); });
    })();

    /* ---------- Card tilt ---------- */
    (function () {
        if (!finePointer || reduceMotion) return;
        $$('[data-tilt]').forEach(function (card) {
            card.addEventListener('mousemove', function (e) {
                var r = card.getBoundingClientRect();
                var rx = ((e.clientY - r.top) / r.height - 0.5) * -7;
                var ry = ((e.clientX - r.left) / r.width - 0.5) * 7;
                card.style.transform = 'perspective(700px) rotateX(' + rx.toFixed(2) + 'deg) rotateY(' + ry.toFixed(2) + 'deg) translateY(-4px)';
            });
            card.addEventListener('mouseleave', function () { card.style.transform = ''; });
        });
    })();

    /* ---------- Spotlight cursor on cards ---------- */
    (function () {
        if (!finePointer) return;
        var sel = '.feature-card, .why-card, .app-card, .frame';
        doc.addEventListener('mousemove', function (e) {
            var t = e.target.closest ? e.target.closest(sel) : null;
            if (!t) return;
            var r = t.getBoundingClientRect();
            t.style.setProperty('--mx', (((e.clientX - r.left) / r.width) * 100).toFixed(1) + '%');
            t.style.setProperty('--my', (((e.clientY - r.top) / r.height) * 100).toFixed(1) + '%');
        }, { passive: true });
    })();

    /* first paint */
    requestTick();
})();
