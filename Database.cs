using Microsoft.Data.Sqlite;
using System.Data;

namespace ParkManager;

public sealed class Database
{
    private readonly string connectionString;

    public Database()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ParkManager");
        Directory.CreateDirectory(folder);
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(folder, "parking.db"), ForeignKeys = true
        }.ToString();
    }

    public void Initialize() => Execute("""
        CREATE TABLE IF NOT EXISTS Vehicles (
            Id INTEGER PRIMARY KEY, Registration TEXT NOT NULL UNIQUE,
            Type TEXT NOT NULL CHECK(Type IN ('Samochód','Motocykl','Bus'))
        );
        CREATE TABLE IF NOT EXISTS Spaces (
            Id INTEGER PRIMARY KEY, Number TEXT NOT NULL UNIQUE
        );
        CREATE TABLE IF NOT EXISTS Tariffs (
            Id INTEGER PRIMARY KEY CHECK(Id=1), Rate INTEGER NOT NULL CHECK(Rate BETWEEN 1 AND 100000)
        );
        CREATE TABLE IF NOT EXISTS Sessions (
            Id INTEGER PRIMARY KEY,
            VehicleId INTEGER NOT NULL REFERENCES Vehicles(Id) ON DELETE RESTRICT,
            SpaceId INTEGER NOT NULL REFERENCES Spaces(Id) ON DELETE RESTRICT,
            Registration TEXT NOT NULL, VehicleType TEXT NOT NULL, SpaceNumber TEXT NOT NULL,
            EntryTime INTEGER NOT NULL, ExitTime INTEGER,
            Rate INTEGER NOT NULL CHECK(Rate>0), Total INTEGER CHECK(Total>=0),
            CHECK((ExitTime IS NULL AND Total IS NULL) OR
                  (ExitTime IS NOT NULL AND Total IS NOT NULL AND ExitTime>=EntryTime))
        );
        CREATE UNIQUE INDEX IF NOT EXISTS ActiveVehicle ON Sessions(VehicleId) WHERE ExitTime IS NULL;
        CREATE UNIQUE INDEX IF NOT EXISTS ActiveSpace ON Sessions(SpaceId) WHERE ExitTime IS NULL;
        INSERT OR IGNORE INTO Tariffs(Id,Rate) VALUES(1,500);
        """);

    private SqliteCommand Command(SqliteConnection connection, string sql, (string, object)[] args)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in args) command.Parameters.AddWithValue(name, value);
        return command;
    }

    public int Execute(string sql, params (string, object)[] args)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = Command(connection, sql, args);
        return command.ExecuteNonQuery();
    }

    public DataTable Read(string sql, params (string, object)[] args)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = Command(connection, sql, args);
        using var reader = command.ExecuteReader();
        var table = new DataTable();
        table.Load(reader);
        return table;
    }
}
