using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class MysDb
{
    private readonly string _connectionString;

    public MysDb(string connectionString)
    {
        _connectionString = connectionString;
    }

    public NpgsqlConnection Oeffne()
    {
        var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        return connection;
    }
}
