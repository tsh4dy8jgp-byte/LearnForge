// lab:begin Write Memory.UnrunByBuild(db, build) returning sorted test names from plan with no row in run for build.
using Microsoft.Data.Sqlite;

public static class Memory
{
    public static string[] UnrunByBuild(SqliteConnection db, int build)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT p.test
            FROM plan p
            LEFT JOIN run r ON r.test = p.test AND r.build = @build
            WHERE r.id IS NULL
            ORDER BY p.test;
            """;
        cmd.Parameters.AddWithValue("@build", build);
        using var reader = cmd.ExecuteReader();
        var tests = new List<string>();
        while (reader.Read())
            tests.Add(reader.GetString(0));
        return tests.ToArray();
    }
}
// lab:end
