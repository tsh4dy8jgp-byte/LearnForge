using Microsoft.Data.Sqlite;

/// <summary>Creates the test tables used by sql-for-tests. Foreign keys are intentionally omitted so broken rows can be seeded.</summary>
public static class Schema
{
    public const string Ddl = """
        CREATE TABLE plan (
            test TEXT PRIMARY KEY
        );
        CREATE TABLE run (
            id INTEGER PRIMARY KEY,
            test TEXT NOT NULL,
            commit_sha TEXT NOT NULL,
            status TEXT NOT NULL,
            run_at TEXT NOT NULL
        );
        CREATE TABLE customer (
            id INTEGER PRIMARY KEY,
            name TEXT NOT NULL,
            email TEXT
        );
        CREATE TABLE orders (
            id INTEGER PRIMARY KEY,
            customer_id INTEGER NOT NULL,
            note TEXT,
            cents INTEGER NOT NULL
        );
        """;

    public static SqliteConnection OpenEmpty()
    {
        var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = Ddl;
        cmd.ExecuteNonQuery();
        return db;
    }
}
