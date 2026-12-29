using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SQLite;
using System.Globalization;
using RoboCam.Web.Models;

namespace RoboCam.Web.Infrastructure
{
    /// <summary>Minimal SQLite storage: auto-creates App_Data\robocam.db, seeds defaults, stores editable site content.</summary>
    public static class Database
    {
        private static readonly object SyncRoot = new object();
        private static bool _ready;

        private static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["Sqlite"].ConnectionString; }
        }

        public static void EnsureReady()
        {
            if (_ready) return;
            lock (SyncRoot)
            {
                if (_ready) return;

                using (var cnn = Open())
                {
                    CreateSchema(cnn);
                    Migrate(cnn);

                    if (Scalar(cnn, "SELECT COUNT(*) FROM SiteSettings") == 0)
                    {
                        using (var cmd = new SQLiteCommand(cnn))
                        {
                            cmd.CommandText = "INSERT INTO SiteSettings (Key, Value) VALUES (@k, @v);";
                            foreach (var pair in DefaultContent.Settings)
                            {
                                cmd.Parameters.Clear();
                                cmd.Parameters.AddWithValue("@k", pair.Key);
                                cmd.Parameters.AddWithValue("@v", pair.Value);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    if (Scalar(cnn, "SELECT COUNT(*) FROM ContentItems") == 0)
                    {
                        using (var cmd = new SQLiteCommand(cnn))
                        {
                            cmd.CommandText = @"INSERT INTO ContentItems (Section, Title, Body, IconKey, SortOrder, IsVisible)
                                                VALUES (@s, @t, @b, @i, @o, 1);";
                            foreach (var list in DefaultContent.Items.Values)
                            {
                                foreach (var item in list)
                                {
                                    cmd.Parameters.Clear();
                                    cmd.Parameters.AddWithValue("@s", item.Section);
                                    cmd.Parameters.AddWithValue("@t", item.Title);
                                    cmd.Parameters.AddWithValue("@b", (object)item.Body ?? DBNull.Value);
                                    cmd.Parameters.AddWithValue("@i", (object)item.IconKey ?? DBNull.Value);
                                    cmd.Parameters.AddWithValue("@o", item.SortOrder);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }

                    if (Scalar(cnn, "SELECT COUNT(*) FROM Projects") == 0)
                    {
                        SeedProjects(cnn);
                    }
                }

                _ready = true;
            }
        }

        private static void CreateSchema(SQLiteConnection cnn)
        {
            using (var cmd = new SQLiteCommand(cnn))
            {
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS SiteSettings (
    Key   TEXT PRIMARY KEY,
    Value TEXT
);
CREATE TABLE IF NOT EXISTS ContentItems (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Section   TEXT NOT NULL,
    Title     TEXT NOT NULL,
    Body      TEXT,
    IconKey   TEXT,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsVisible INTEGER NOT NULL DEFAULT 1
);
CREATE TABLE IF NOT EXISTS Projects (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Title     TEXT NOT NULL,
    Category  TEXT NOT NULL,
    Location  TEXT NOT NULL,
    Duration  TEXT NOT NULL,
    Frames    INTEGER NOT NULL,
    ImageKey  TEXT NOT NULL,
    ImagePath TEXT,
    Summary   TEXT NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsVisible INTEGER NOT NULL DEFAULT 1
);
CREATE TABLE IF NOT EXISTS Leads (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName    TEXT NOT NULL,
    Phone       TEXT NOT NULL,
    Company     TEXT,
    ProjectType TEXT,
    Message     TEXT,
    CreatedAt   TEXT NOT NULL
);";
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Adds columns to pre-CMS databases (no-op errors ignored for fresh databases).</summary>
        private static void Migrate(SQLiteConnection cnn)
        {
            TryExec(cnn, "ALTER TABLE Projects ADD COLUMN ImagePath TEXT");
            TryExec(cnn, "ALTER TABLE Projects ADD COLUMN SortOrder INTEGER NOT NULL DEFAULT 0");
            TryExec(cnn, "ALTER TABLE Projects ADD COLUMN IsVisible INTEGER NOT NULL DEFAULT 1");
        }

        private static void TryExec(SQLiteConnection cnn, string sql)
        {
            try { using (var cmd = new SQLiteCommand(sql, cnn)) { cmd.ExecuteNonQuery(); } }
            catch (SQLiteException) { /* column already exists */ }
        }

        // ---------- site content ----------

        public static Dictionary<string, string> GetSettings()
        {
            var map = new Dictionary<string, string>();
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand("SELECT Key, Value FROM SiteSettings", cnn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read()) { map[Convert.ToString(r["Key"])] = Convert.ToString(r["Value"]); }
            }
            return map;
        }

        public static void SaveSettings(Dictionary<string, string> values)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(cnn))
            {
                cmd.CommandText = @"INSERT INTO SiteSettings (Key, Value) VALUES (@k, @v)
                                    ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;";
                foreach (var pair in values)
                {
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@k", pair.Key);
                    cmd.Parameters.AddWithValue("@v", (object)pair.Value ?? "");
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static Dictionary<string, List<ContentItem>> GetContent()
        {
            var map = new Dictionary<string, List<ContentItem>>();
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(
                "SELECT Id, Section, Title, Body, IconKey, SortOrder, IsVisible FROM ContentItems ORDER BY Section, SortOrder, Id", cnn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    var item = new ContentItem
                    {
                        Id = Convert.ToInt32(r["Id"]),
                        Section = Convert.ToString(r["Section"]),
                        Title = Convert.ToString(r["Title"]),
                        Body = Convert.ToString(r["Body"]),
                        IconKey = Convert.ToString(r["IconKey"]),
                        SortOrder = Convert.ToInt32(r["SortOrder"]),
                        IsVisible = Convert.ToInt32(r["IsVisible"]) == 1
                    };
                    List<ContentItem> list;
                    if (!map.TryGetValue(item.Section, out list)) { list = new List<ContentItem>(); map[item.Section] = list; }
                    list.Add(item);
                }
            }
            return map;
        }

        public static void SaveContentItem(ContentItem item)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(cnn))
            {
                cmd.CommandText = @"UPDATE ContentItems
                                    SET Title = @t, Body = @b, IconKey = @i, SortOrder = @o, IsVisible = @v
                                    WHERE Id = @id;";
                cmd.Parameters.AddWithValue("@t", item.Title);
                cmd.Parameters.AddWithValue("@b", (object)item.Body ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@i", (object)item.IconKey ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@o", item.SortOrder);
                cmd.Parameters.AddWithValue("@v", item.IsVisible ? 1 : 0);
                cmd.Parameters.AddWithValue("@id", item.Id);
                cmd.ExecuteNonQuery();
            }
        }

        public static void AddContentItem(ContentItem item)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(cnn))
            {
                cmd.CommandText = @"INSERT INTO ContentItems (Section, Title, Body, IconKey, SortOrder, IsVisible)
                                    VALUES (@s, @t, @b, @i, @o, @v);";
                cmd.Parameters.AddWithValue("@s", item.Section);
                cmd.Parameters.AddWithValue("@t", item.Title);
                cmd.Parameters.AddWithValue("@b", (object)item.Body ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@i", (object)item.IconKey ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@o", item.SortOrder);
                cmd.Parameters.AddWithValue("@v", 1);
                cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteContentItem(int id)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand("DELETE FROM ContentItems WHERE Id = @id", cnn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static void ReplaceSpecGroup(string oldGroup, string newGroup, List<KeyValuePair<string, string>> rows)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(cnn))
            {
                cmd.CommandText = "DELETE FROM ContentItems WHERE Section = 'spec' AND IconKey = @g;";
                cmd.Parameters.AddWithValue("@g", oldGroup);
                cmd.ExecuteNonQuery();

                cmd.CommandText = @"INSERT INTO ContentItems (Section, Title, Body, IconKey, SortOrder, IsVisible)
                                    VALUES ('spec', @t, @b, @g, @o, 1);";
                for (var i = 0; i < rows.Count; i++)
                {
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@t", rows[i].Key);
                    cmd.Parameters.AddWithValue("@b", rows[i].Value);
                    cmd.Parameters.AddWithValue("@g", newGroup);
                    cmd.Parameters.AddWithValue("@o", i + 1);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static List<string> GetSpecGroups()
        {
            var groups = new List<string>();
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(
                "SELECT IconKey, MIN(SortOrder) AS Mo FROM ContentItems WHERE Section = 'spec' GROUP BY IconKey ORDER BY Mo", cnn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read()) { groups.Add(Convert.ToString(r["IconKey"])); }
            }
            return groups;
        }

        // ---------- projects ----------

        public static List<ProjectItem> GetProjects(bool onlyVisible)
        {
            EnsureReady();
            var list = new List<ProjectItem>();
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(
                "SELECT Id, Title, Category, Location, Duration, Frames, ImageKey, ImagePath, Summary, SortOrder, IsVisible FROM Projects" +
                (onlyVisible ? " WHERE IsVisible = 1" : "") + " ORDER BY SortOrder, Id", cnn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    list.Add(new ProjectItem
                    {
                        Id = Convert.ToInt32(r["Id"]),
                        Title = Convert.ToString(r["Title"]),
                        Category = Convert.ToString(r["Category"]),
                        Location = Convert.ToString(r["Location"]),
                        Duration = Convert.ToString(r["Duration"]),
                        Frames = Convert.ToInt32(r["Frames"]),
                        ImageKey = Convert.ToString(r["ImageKey"]),
                        ImagePath = r["ImagePath"] == DBNull.Value ? null : Convert.ToString(r["ImagePath"]),
                        Summary = Convert.ToString(r["Summary"]),
                        SortOrder = Convert.ToInt32(r["SortOrder"]),
                        IsVisible = Convert.ToInt32(r["IsVisible"]) == 1
                    });
                }
            }
            return list;
        }

        public static void SaveProject(ProjectItem p)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(cnn))
            {
                if (p.Id == 0)
                {
                    cmd.CommandText = @"INSERT INTO Projects (Title, Category, Location, Duration, Frames, ImageKey, ImagePath, Summary, SortOrder, IsVisible)
                                        VALUES (@t, @c, @l, @d, @f, @k, @img, @s, @o, @v);";
                }
                else
                {
                    cmd.CommandText = @"UPDATE Projects
                                        SET Title = @t, Category = @c, Location = @l, Duration = @d, Frames = @f,
                                            ImageKey = @k, ImagePath = @img, Summary = @s, SortOrder = @o, IsVisible = @v
                                        WHERE Id = @id;";
                    cmd.Parameters.AddWithValue("@id", p.Id);
                }
                cmd.Parameters.AddWithValue("@t", p.Title);
                cmd.Parameters.AddWithValue("@c", p.Category);
                cmd.Parameters.AddWithValue("@l", p.Location);
                cmd.Parameters.AddWithValue("@d", p.Duration);
                cmd.Parameters.AddWithValue("@f", p.Frames);
                cmd.Parameters.AddWithValue("@k", p.ImageKey);
                cmd.Parameters.AddWithValue("@img", (object)p.ImagePath ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@s", p.Summary);
                cmd.Parameters.AddWithValue("@o", p.SortOrder);
                cmd.Parameters.AddWithValue("@v", p.IsVisible ? 1 : 0);
                cmd.ExecuteNonQuery();
            }
        }

        public static ProjectItem GetProject(int id)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(
                "SELECT Id, Title, Category, Location, Duration, Frames, ImageKey, ImagePath, Summary, SortOrder, IsVisible FROM Projects WHERE Id = @id", cnn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    return new ProjectItem
                    {
                        Id = Convert.ToInt32(r["Id"]),
                        Title = Convert.ToString(r["Title"]),
                        Category = Convert.ToString(r["Category"]),
                        Location = Convert.ToString(r["Location"]),
                        Duration = Convert.ToString(r["Duration"]),
                        Frames = Convert.ToInt32(r["Frames"]),
                        ImageKey = Convert.ToString(r["ImageKey"]),
                        ImagePath = r["ImagePath"] == DBNull.Value ? null : Convert.ToString(r["ImagePath"]),
                        Summary = Convert.ToString(r["Summary"]),
                        SortOrder = Convert.ToInt32(r["SortOrder"]),
                        IsVisible = Convert.ToInt32(r["IsVisible"]) == 1
                    };
                }
            }
        }

        public static void DeleteProject(int id)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand("DELETE FROM Projects WHERE Id = @id", cnn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static void SetProjectImage(int id, string imagePath)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand("UPDATE Projects SET ImagePath = @img WHERE Id = @id", cnn))
            {
                cmd.Parameters.AddWithValue("@img", (object)imagePath ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }

        // ---------- leads ----------

        public static List<LeadItem> GetLeads()
        {
            var list = new List<LeadItem>();
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(
                "SELECT Id, FullName, Phone, Company, ProjectType, Message, CreatedAt FROM Leads ORDER BY Id DESC", cnn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    list.Add(new LeadItem
                    {
                        Id = Convert.ToInt32(r["Id"]),
                        FullName = Convert.ToString(r["FullName"]),
                        Phone = Convert.ToString(r["Phone"]),
                        Company = r["Company"] == DBNull.Value ? "" : Convert.ToString(r["Company"]),
                        ProjectType = r["ProjectType"] == DBNull.Value ? "" : Convert.ToString(r["ProjectType"]),
                        Message = r["Message"] == DBNull.Value ? "" : Convert.ToString(r["Message"]),
                        CreatedAt = Convert.ToString(r["CreatedAt"])
                    });
                }
            }
            return list;
        }

        public static long InsertLead(QuoteForm form)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand(cnn))
            {
                cmd.CommandText = @"
INSERT INTO Leads (FullName, Phone, Company, ProjectType, Message, CreatedAt)
VALUES (@name, @phone, @company, @type, @message, @created);";
                cmd.Parameters.AddWithValue("@name", form.FullName.Trim());
                cmd.Parameters.AddWithValue("@phone", form.Phone.Trim());
                cmd.Parameters.AddWithValue("@company", (object)form.Company ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@type", (object)form.ProjectType ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@message", (object)form.Message ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@created", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                cmd.ExecuteNonQuery();
                return cnn.LastInsertRowId;
            }
        }

        public static void DeleteLead(int id)
        {
            using (var cnn = Open())
            using (var cmd = new SQLiteCommand("DELETE FROM Leads WHERE Id = @id", cnn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static long Scalar(SQLiteConnection cnn, string sql)
        {
            using (var cmd = new SQLiteCommand(sql, cnn)) { return Convert.ToInt64(cmd.ExecuteScalar()); }
        }

        private static SQLiteConnection Open()
        {
            var cnn = new SQLiteConnection(ConnectionString);
            cnn.Open();
            return cnn;
        }

        private static void SeedProjects(SQLiteConnection cnn)
        {
            const string sql = @"INSERT INTO Projects (Title, Category, Location, Duration, Frames, ImageKey, Summary, SortOrder, IsVisible)
VALUES (@t, @c, @l, @d, @f, @k, @s, @o, 1);";
            var rows = new[]
            {
                new { t = "برج مسکونی آسمان", c = "ساختمانی", l = "تهران، منطقه ۲۲", d = "۱۴ ماه", f = 105000L, k = "tower", s = "ثبت پیوسته‌ی ساخت از پی‌ریزی تا تحویل؛ ۱۰۵ هزار فریم در چهار فصل.", o = 1 },
                new { t = "پل کابل‌نگهدار کارون", c = "عمرانی", l = "اهواز", d = "۹ ماه", f = 78000L, k = "bridge", s = "عکاسی شبانه‌روزی عملیات کابل‌گذاری و عرشه‌ریزی روی رودخانه.", o = 2 },
                new { t = "پالایشگاه فاز ۱۴ پارس", c = "صنعتی", l = "بوشهر", d = "۲۰ ماه", f = 146000L, k = "refinery", s = "مستندسازی پیشرفت تجهیزات در شرایط سخت آب‌وهوایی.", o = 3 },
                new { t = "نیروگاه خورشیدی مهر", c = "انرژی", l = "یزد", d = "۱۱ ماه", f = 80000L, k = "solar", s = "نصب ۴۸ هزار پنل خورشیدی در یک تایم‌لپس سه‌دقیقه‌ای.", o = 4 }
            };
            using (var cmd = new SQLiteCommand(sql, cnn))
            {
                foreach (var row in rows)
                {
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@t", row.t);
                    cmd.Parameters.AddWithValue("@c", row.c);
                    cmd.Parameters.AddWithValue("@l", row.l);
                    cmd.Parameters.AddWithValue("@d", row.d);
                    cmd.Parameters.AddWithValue("@f", row.f);
                    cmd.Parameters.AddWithValue("@k", row.k);
                    cmd.Parameters.AddWithValue("@s", row.s);
                    cmd.Parameters.AddWithValue("@o", row.o);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
