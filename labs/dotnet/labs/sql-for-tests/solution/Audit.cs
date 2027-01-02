using Microsoft.Data.Sqlite;

public static class Audit
{
    /// <summary>
    /// Returns sorted labels for every integrity problem found in customer and orders:
    /// - "orphan:order:{id}" for orders with no matching customer row
    /// - "duplicate:email:{email}" for non-null emails shared by more than one customer
    /// - "null:customer:{id}" for customers whose email IS NULL
    /// </summary>
    public static string[] FindBroken(SqliteConnection db)
    {
        // lab:begin Challenge: combine orphan, duplicate email, and null email checks into sorted labels.
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT 'orphan:order:' || o.id AS label
            FROM orders o
            LEFT JOIN customer c ON c.id = o.customer_id
            WHERE c.id IS NULL
            UNION ALL
            SELECT 'duplicate:email:' || email AS label
            FROM customer
            WHERE email IS NOT NULL
            GROUP BY email
            HAVING COUNT(*) > 1
            UNION ALL
            SELECT 'null:customer:' || id AS label
            FROM customer
            WHERE email IS NULL
            ORDER BY label;
            """;
        using var reader = cmd.ExecuteReader();
        var labels = new List<string>();
        while (reader.Read())
            labels.Add(reader.GetString(0));
        return labels.ToArray();
        // lab:end
    }
}
