using Microsoft.Data.Sqlite;

public static class Queries
{
    /// <summary>Returns (test, status) for the newest run of each test, ordered by test. Ties on run_at are broken by highest id.</summary>
    public static (string Test, string Status)[] LatestResults(SqliteConnection db)
    {
        // lab:begin Step 1: pick the newest row per test using ROW_NUMBER() OVER (PARTITION BY ... ORDER BY ...).
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT test, status
            FROM (
                SELECT test, status,
                       ROW_NUMBER() OVER (PARTITION BY test ORDER BY run_at DESC, id DESC) AS rn
                FROM run
            )
            WHERE rn = 1
            ORDER BY test;
            """;
        using var reader = cmd.ExecuteReader();
        var rows = new List<(string Test, string Status)>();
        while (reader.Read())
            rows.Add((reader.GetString(0), reader.GetString(1)));
        return rows.ToArray();
        // lab:end
    }

    /// <summary>Returns sorted test names that have both a 'green' and a 'red' row on the given commit.</summary>
    public static string[] FlakyTests(SqliteConnection db, string commit)
    {
        // lab:begin Step 2: group runs on the commit by test and require both 'green' and 'red' in HAVING.
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT test
            FROM run
            WHERE commit_sha = @commit
            GROUP BY test
            HAVING SUM(CASE WHEN status = 'green' THEN 1 ELSE 0 END) > 0
               AND SUM(CASE WHEN status = 'red' THEN 1 ELSE 0 END) > 0
            ORDER BY test;
            """;
        cmd.Parameters.AddWithValue("@commit", commit);
        using var reader = cmd.ExecuteReader();
        var tests = new List<string>();
        while (reader.Read())
            tests.Add(reader.GetString(0));
        return tests.ToArray();
        // lab:end
    }

    /// <summary>Returns sorted test names from plan that have no row in run for the given commit.</summary>
    public static string[] NeverRunOnCommit(SqliteConnection db, string commit)
    {
        // lab:begin Step 3: LEFT JOIN run with the commit filter in ON, not in WHERE.
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT p.test
            FROM plan p
            LEFT JOIN run r ON r.test = p.test AND r.commit_sha = @commit
            WHERE r.id IS NULL
            ORDER BY p.test;
            """;
        cmd.Parameters.AddWithValue("@commit", commit);
        using var reader = cmd.ExecuteReader();
        var tests = new List<string>();
        while (reader.Read())
            tests.Add(reader.GetString(0));
        return tests.ToArray();
        // lab:end
    }

    /// <summary>Returns sorted order ids whose note is not 'flagged', preserving rows where note IS NULL.</summary>
    public static int[] UnflaggedOrders(SqliteConnection db)
    {
        // lab:begin Step 4: keep rows where note IS NULL instead of dropping them with <> 'flagged'.
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT id
            FROM orders
            WHERE COALESCE(note, '') <> 'flagged'
            ORDER BY id;
            """;
        using var reader = cmd.ExecuteReader();
        var ids = new List<int>();
        while (reader.Read())
            ids.Add(reader.GetInt32(0));
        return ids.ToArray();
        // lab:end
    }

    /// <summary>Returns sorted order ids whose customer_id does not exist in customer.</summary>
    public static int[] OrphanOrders(SqliteConnection db)
    {
        // lab:begin Step 5: LEFT JOIN customer and keep rows where c.id IS NULL.
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT o.id
            FROM orders o
            LEFT JOIN customer c ON c.id = o.customer_id
            WHERE c.id IS NULL
            ORDER BY o.id;
            """;
        using var reader = cmd.ExecuteReader();
        var ids = new List<int>();
        while (reader.Read())
            ids.Add(reader.GetInt32(0));
        return ids.ToArray();
        // lab:end
    }

    /// <summary>Returns sorted order ids for the customer with the exact given name, safely handling quotes and SQL injection inputs.</summary>
    public static int[] OrdersForCustomer(SqliteConnection db, string customerName)
    {
        // lab:begin Step 6: bind @name as a SQL parameter instead of interpolating customerName into SQL.
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT o.id
            FROM orders o
            INNER JOIN customer c ON c.id = o.customer_id
            WHERE c.name = @name
            ORDER BY o.id;
            """;
        cmd.Parameters.AddWithValue("@name", customerName);
        using var reader = cmd.ExecuteReader();
        var ids = new List<int>();
        while (reader.Read())
            ids.Add(reader.GetInt32(0));
        return ids.ToArray();
        // lab:end
    }
}
