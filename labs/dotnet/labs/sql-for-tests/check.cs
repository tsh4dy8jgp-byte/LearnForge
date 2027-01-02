using Labs.Checks;
using Microsoft.Data.Sqlite;

internal static class Seed
{
    public static void Exec(SqliteConnection db, string sql)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
}

public static class Step1
{
    public static void Run()
    {
        using var db = Schema.OpenEmpty();
        Seed.Exec(db, """
            INSERT INTO run (id, test, commit_sha, status, run_at) VALUES
                (1, 'login', 'c1', 'red',   '2026-01-01T10:00:00Z'),
                (2, 'login', 'c2', 'green', '2026-01-01T11:00:00Z'),
                (3, 'login', 'c1', 'red',   '2026-01-01T09:00:00Z'),
                (4, 'pay',   'c1', 'green', '2026-01-01T12:00:00Z'),
                (5, 'pay',   'c2', 'red',   '2026-01-01T12:00:00Z'),
                (6, 'cart',  'c1', 'green', '2026-01-01T08:00:00Z');
            """);
        Check.Sequence(
            [("cart", "green"), ("login", "green"), ("pay", "red")],
            Queries.LatestResults(db),
            "newest status per test",
            "Queries.LatestResults: partition by test, order by run_at DESC then id DESC");
    }
}

public static class Step2
{
    public static void Run()
    {
        using var db = Schema.OpenEmpty();
        Seed.Exec(db, """
            INSERT INTO run (id, test, commit_sha, status, run_at) VALUES
                (1, 'checkout', 'abc', 'green', '2026-01-01T10:00:00Z'),
                (2, 'checkout', 'abc', 'red',   '2026-01-01T10:01:00Z'),
                (3, 'search',   'abc', 'green', '2026-01-01T10:00:00Z'),
                (4, 'search',   'abc', 'skip',  '2026-01-01T10:01:00Z'),
                (5, 'auth',     'abc', 'red',   '2026-01-01T10:00:00Z'),
                (6, 'auth',     'def', 'green', '2026-01-01T10:01:00Z'),
                (7, 'billing',  'abc', 'red',   '2026-01-01T10:00:00Z'),
                (8, 'billing',  'abc', 'green', '2026-01-01T10:02:00Z');
            """);
        Check.Sequence(
            ["billing", "checkout"],
            Queries.FlakyTests(db, "abc"),
            "flaky tests with both green and red on commit abc",
            "Queries.FlakyTests: require both green and red on the same commit, ignore skip");
    }
}

public static class Step3
{
    public static void Run()
    {
        using var db = Schema.OpenEmpty();
        Seed.Exec(db, """
            INSERT INTO plan (test) VALUES ('alpha'), ('beta'), ('gamma');
            INSERT INTO run (id, test, commit_sha, status, run_at) VALUES
                (1, 'alpha', 'abc', 'green', '2026-01-01T10:00:00Z'),
                (2, 'beta',  'old', 'green', '2026-01-01T09:00:00Z');
            """);
        Check.Sequence(
            ["beta", "gamma"],
            Queries.NeverRunOnCommit(db, "abc"),
            "planned tests with no run on commit abc",
            "Queries.NeverRunOnCommit: put the commit filter in ON, not WHERE");
    }
}

public static class Step4
{
    public static void Run()
    {
        using var db = Schema.OpenEmpty();
        Seed.Exec(db, """
            INSERT INTO orders (id, customer_id, note, cents) VALUES
                (1, 1, 'flagged', 500),
                (2, 1, 'ok',      700),
                (3, 1, NULL,      900),
                (4, 1, 'vip',     300);
            """);
        Check.Sequence(
            [2, 3, 4],
            Queries.UnflaggedOrders(db),
            "unflagged order ids including NULL notes",
            "Queries.UnflaggedOrders: preserve rows where note IS NULL");
    }
}

public static class Step5
{
    public static void Run()
    {
        using var db = Schema.OpenEmpty();
        Seed.Exec(db, """
            INSERT INTO customer (id, name, email) VALUES
                (1, 'Ana', 'ana@shop.test'),
                (2, 'Ben', 'ben@shop.test');
            INSERT INTO orders (id, customer_id, note, cents) VALUES
                (10, 1, NULL, 500),
                (11, 99, NULL, 200),
                (12, 2, 'ok', 300),
                (13, 42, NULL, 100);
            """);
        Check.Sequence(
            [11, 13],
            Queries.OrphanOrders(db),
            "orphan order ids without a matching customer",
            "Queries.OrphanOrders: LEFT JOIN customer and filter c.id IS NULL");
    }
}

public static class Step6
{
    public static void Run()
    {
        using var db = Schema.OpenEmpty();
        Seed.Exec(db, """
            INSERT INTO customer (id, name, email) VALUES
                (1, 'Ana', 'ana@shop.test'),
                (2, 'O''Brien', 'obrien@shop.test');
            INSERT INTO orders (id, customer_id, note, cents) VALUES
                (10, 1, NULL, 500),
                (11, 1, NULL, 700),
                (12, 2, NULL, 900);
            """);
        Check.Sequence([10, 11], Queries.OrdersForCustomer(db, "Ana"), "orders for Ana", "Queries.OrdersForCustomer");
        int[] obrien;
        try { obrien = Queries.OrdersForCustomer(db, "O'Brien"); }
        catch (SqliteException error) { Check.Fail("apostrophe handled as data", error.Message, "Queries.OrdersForCustomer: bind @name parameter"); return; }
        Check.Sequence([12], obrien, "orders for O'Brien", "Queries.OrdersForCustomer: bind @name parameter");
        int[] injected;
        try { injected = Queries.OrdersForCustomer(db, "' OR '1'='1"); }
        catch (SqliteException error) { Check.Fail("injection input returns empty list", error.Message, "Queries.OrdersForCustomer: bind @name parameter"); return; }
        Check.Sequence([], injected, "orders for injection payload", "Queries.OrdersForCustomer: bind @name parameter");
    }
}

public static class Step7
{
    public static void Run()
    {
        using var db = Schema.OpenEmpty();
        Seed.Exec(db, """
            INSERT INTO customer (id, name, email) VALUES
                (1, 'Ana', 'dup@shop.test'),
                (2, 'Ben', 'dup@shop.test'),
                (3, 'Cid', NULL),
                (4, 'Dan', 'dan@shop.test'),
                (5, 'Eve', NULL);
            INSERT INTO orders (id, customer_id, note, cents) VALUES
                (10, 1, NULL, 500),
                (11, 77, NULL, 600),
                (12, 88, NULL, 700);
            """);
        Check.Sequence(
            ["duplicate:email:dup@shop.test", "null:customer:3", "null:customer:5", "orphan:order:11", "orphan:order:12"],
            Audit.FindBroken(db),
            "integrity audit labels",
            "Audit.FindBroken: include orphan orders, duplicate non-null emails, and null emails sorted");

        using var clean = Schema.OpenEmpty();
        Seed.Exec(clean, """
            INSERT INTO customer (id, name, email) VALUES (1, 'Ana', 'ana@shop.test');
            INSERT INTO orders (id, customer_id, note, cents) VALUES (10, 1, NULL, 500);
            """);
        Check.Sequence([], Audit.FindBroken(clean), "clean database audit labels", "Audit.FindBroken");
    }
}

public static class Step8
{
    public static void Run()
    {
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        Seed.Exec(db, """
            CREATE TABLE plan (test TEXT PRIMARY KEY);
            CREATE TABLE run (id INTEGER PRIMARY KEY, test TEXT NOT NULL, build INTEGER NOT NULL, status TEXT NOT NULL);
            INSERT INTO plan (test) VALUES ('login'), ('checkout'), ('search');
            INSERT INTO run (id, test, build, status) VALUES
                (1, 'login',  42, 'green'),
                (2, 'search', 41, 'green');
            """);
        Check.Sequence(
            ["checkout", "search"],
            Memory.UnrunByBuild(db, 42),
            "planned tests not run in build 42",
            "Memory.UnrunByBuild: filter r.build = @build inside ON, not WHERE");
    }
}
