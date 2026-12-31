using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using FlutterAuthGen;
using Microsoft.Data.Sqlite;

namespace ApiMock
{
    /// <summary>Keeps the items of the test servers in one SQLite file, so they are still there after a restart.</summary>
    public sealed class SqliteRecords : IRecords
    {
#pragma warning disable CA2255 // every program with this library can keep data in a file, without a line of its own
        [ModuleInitializer] internal static void Use() { AuthServer.Database = file => new SqliteRecords(file); }
#pragma warning restore CA2255
        readonly SqliteConnection db;

        public SqliteRecords(string file)
        {
            try
            {
                if (Path.GetDirectoryName(Path.GetFullPath(file)) is { Length: > 0 } folder) Directory.CreateDirectory(folder);
                db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Pooling = false, DefaultTimeout = 10 }.ToString()); db.Open();
                Run("PRAGMA journal_mode = WAL"); Run("CREATE TABLE IF NOT EXISTS collections (name TEXT PRIMARY KEY, last_id INTEGER NOT NULL)");
                Run("CREATE TABLE IF NOT EXISTS items (collection TEXT NOT NULL, id TEXT NOT NULL, position INTEGER PRIMARY KEY AUTOINCREMENT, json TEXT NOT NULL, UNIQUE (collection, id))");
            }
            catch (SqliteException e) { db?.Dispose(); throw new InputException(Lang.T("تعذّر فتح ملف البيانات: ") + file + "\n" + e.Message); }
        }

        SqliteCommand Command(string sql, params object[] values) { var c = db.CreateCommand(); c.CommandText = sql; for (var i = 0; i < values.Length; i++) c.Parameters.AddWithValue("$" + (i + 1), values[i]); return c; }
        int Run(string sql, params object[] values) { using var c = Command(sql, values); return c.ExecuteNonQuery(); }

        public bool Has(string name) { using var c = Command("SELECT 1 FROM collections WHERE name = $1", name); return c.ExecuteScalar() != null; }
        public List<Dictionary<string, object>> All(string name)
        {
            var list = new List<Dictionary<string, object>>(); using var c = Command("SELECT json FROM items WHERE collection = $1 ORDER BY position", name); using var r = c.ExecuteReader();
            while (r.Read()) list.Add((Dictionary<string, object>)Analyzer.Parse(r.GetString(0), name)); return list;
        }
        public void Put(string name, string id, Dictionary<string, object> item)
        {
            Run("INSERT INTO items (collection, id, json) VALUES ($1, $2, $3) ON CONFLICT (collection, id) DO UPDATE SET json = excluded.json", name, id, AuthServer.Serialize(item));
            if (long.TryParse(id, out var n)) Run("UPDATE collections SET last_id = max(last_id, $2) WHERE name = $1", name, n);
        }
        public bool Delete(string name, string id) { return Run("DELETE FROM items WHERE collection = $1 AND id = $2", name, id) > 0; }
        public void Replace(string name, List<KeyValuePair<string, Dictionary<string, object>>> items)
        {
            Run("BEGIN IMMEDIATE");
            try { Run("DELETE FROM items WHERE collection = $1", name); Run("INSERT INTO collections (name, last_id) VALUES ($1, 0) ON CONFLICT (name) DO UPDATE SET last_id = 0", name); foreach (var i in items) Put(name, i.Key, i.Value); Run("COMMIT"); }
            catch { Run("ROLLBACK"); throw; }
        }
        public long NextId(string name) { using var c = Command("SELECT last_id FROM collections WHERE name = $1", name); return Convert.ToInt64(c.ExecuteScalar() ?? 0L) + 1; }
        public void Dispose() { db.Dispose(); }
    }
}
