using Microsoft.Data.Sqlite;
using BCrypt.Net;

public sealed class UserService
{
    private readonly string _db = "users.db";

    public void EnsureDatabase()
    {
        using var con = new SqliteConnection("Data Source=" + _db);
        con.Open();

        var cmd = con.CreateCommand();
        cmd.CommandText =
        @"CREATE TABLE IF NOT EXISTS users (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            username TEXT UNIQUE NOT NULL,
            password_hash TEXT NOT NULL,
            role TEXT NOT NULL,
            created_utc TEXT NOT NULL
        );";
        cmd.ExecuteNonQuery();

        cmd = con.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM users";
        long count = (long)cmd.ExecuteScalar();

        if (count == 0)
        {
            CreateUser("admin", "admin", "admin");
        }
    }

    public User GetUser(string username)
    {
        using var con = new SqliteConnection("Data Source=" + _db);
        con.Open();

        var cmd = con.CreateCommand();
        cmd.CommandText =
        "SELECT id, username, password_hash, role, created_utc FROM users WHERE username=$u";
        cmd.Parameters.AddWithValue("$u", username);

        using var r = cmd.ExecuteReader();

        if (!r.Read()) return null;

        return new User
        {
            Id = r.GetInt32(0),
            Username = r.GetString(1),
            PasswordHash = r.GetString(2),
            Role = r.GetString(3),
            CreatedUtc = r.GetString(4)
        };
    }

    public void CreateUser(string username, string password, string role)
    {
        using var con = new SqliteConnection("Data Source=" + _db);
        con.Open();

        string hash = BCrypt.Net.BCrypt.HashPassword(password);

        var cmd = con.CreateCommand();
        cmd.CommandText =
        @"INSERT INTO users (username,password_hash,role,created_utc)
          VALUES ($u,$p,$r,$c)";

        cmd.Parameters.AddWithValue("$u", username);
        cmd.Parameters.AddWithValue("$p", hash);
        cmd.Parameters.AddWithValue("$r", role);
        cmd.Parameters.AddWithValue("$c", DateTime.UtcNow.ToString("o"));

        cmd.ExecuteNonQuery();
    }

    public bool Verify(string username, string password, out User user)
    {
        user = GetUser(username);
        if (user == null) return false;

        return BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
    }
}
