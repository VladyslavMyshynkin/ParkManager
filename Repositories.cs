using System.Data;

namespace ParkManager;

public sealed class VehicleRepository
{
    private readonly Database db;
    public VehicleRepository(Database db) => this.db = db;
    public DataTable All() => db.Read("SELECT Id, Registration AS [Numer rejestracyjny], Type AS [Typ] FROM Vehicles ORDER BY Registration");
    public void Add(Vehicle v) => db.Execute("INSERT INTO Vehicles(Registration,Type) VALUES($reg,$type)", ("$reg", v.Registration), ("$type", v.Type));
    public void Update(Vehicle v)
    {
        if (db.Execute("UPDATE Vehicles SET Registration=$reg,Type=$type WHERE Id=$id AND NOT EXISTS(SELECT 1 FROM Sessions WHERE VehicleId=$id AND ExitTime IS NULL)",
            ("$reg", v.Registration), ("$type", v.Type), ("$id", v.Id)) == 0)
            throw new InvalidOperationException("Nie można zmienić pojazdu podczas postoju.");
    }
    public void Delete(int id) => db.Execute("DELETE FROM Vehicles WHERE Id=$id", ("$id", id));
    public List<Vehicle> Available() => db.Read("SELECT Id,Registration,Type FROM Vehicles v WHERE NOT EXISTS(SELECT 1 FROM Sessions s WHERE s.VehicleId=v.Id AND s.ExitTime IS NULL) ORDER BY Registration")
        .AsEnumerable().Select(r => Vehicle.Create(Convert.ToInt32(r[0]), (string)r[1], (string)r[2])).ToList();
}

public sealed class SpaceRepository
{
    private readonly Database db;
    public SpaceRepository(Database db) => this.db = db;
    public DataTable All() => db.Read("""
        SELECT p.Id, p.Number AS [Numer miejsca],
        CASE WHEN EXISTS(SELECT 1 FROM Sessions s WHERE s.SpaceId=p.Id AND s.ExitTime IS NULL)
        THEN 'Zajęte' ELSE 'Wolne' END AS [Status] FROM Spaces p ORDER BY p.Number
        """);
    public void Add(ParkingSpace p) => db.Execute("INSERT INTO Spaces(Number) VALUES($number)", ("$number", p.Number));
    public void Update(ParkingSpace p)
    {
        if (db.Execute("UPDATE Spaces SET Number=$number WHERE Id=$id AND NOT EXISTS(SELECT 1 FROM Sessions WHERE SpaceId=$id AND ExitTime IS NULL)",
            ("$number", p.Number), ("$id", p.Id)) == 0)
            throw new InvalidOperationException("Nie można zmienić zajętego miejsca.");
    }
    public void Delete(int id) => db.Execute("DELETE FROM Spaces WHERE Id=$id", ("$id", id));
    public List<ParkingSpace> Available() => db.Read("SELECT Id,Number FROM Spaces p WHERE NOT EXISTS(SELECT 1 FROM Sessions s WHERE s.SpaceId=p.Id AND s.ExitTime IS NULL) ORDER BY Number")
        .AsEnumerable().Select(r => new ParkingSpace(Convert.ToInt32(r[0]), (string)r[1])).ToList();
}

public sealed class SessionRepository
{
    private readonly Database db;
    public SessionRepository(Database db) => this.db = db;
    public Tariff GetTariff() => new(Convert.ToInt64(db.Read("SELECT Rate FROM Tariffs WHERE Id=1").Rows[0][0]) / 100m);
    public void SaveTariff(Tariff tariff) => db.Execute("UPDATE Tariffs SET Rate=$rate WHERE Id=1", ("$rate", tariff.Grosze));

    public void Start(Vehicle vehicle, ParkingSpace space, DateTimeOffset entry)
    {
        int count = db.Execute("""
            INSERT INTO Sessions(VehicleId,SpaceId,Registration,VehicleType,SpaceNumber,EntryTime,Rate)
            SELECT v.Id,p.Id,v.Registration,v.Type,p.Number,$entry,t.Rate
            FROM Vehicles v CROSS JOIN Spaces p CROSS JOIN Tariffs t
            WHERE v.Id=$vehicle AND p.Id=$space AND t.Id=1
            """, ("$vehicle", vehicle.Id), ("$space", space.Id), ("$entry", entry.ToUnixTimeSeconds()));
        if (count != 1) throw new InvalidOperationException("Nie znaleziono pojazdu lub miejsca.");
    }

    public ParkingSession Active(int id)
    {
        var rows = db.Read("SELECT Id,VehicleId,Registration,VehicleType,EntryTime,Rate FROM Sessions WHERE Id=$id AND ExitTime IS NULL", ("$id", id));
        if (rows.Rows.Count == 0) throw new InvalidOperationException("Postój został już zakończony.");
        var r = rows.Rows[0];
        return new ParkingSession(Convert.ToInt32(r[0]), Vehicle.Create(Convert.ToInt32(r[1]), (string)r[2], (string)r[3]),
            DateTimeOffset.FromUnixTimeSeconds(Convert.ToInt64(r[4])), new Tariff(Convert.ToInt64(r[5]) / 100m));
    }

    public void Finish(int id, DateTimeOffset exit, long total)
    {
        if (db.Execute("UPDATE Sessions SET ExitTime=$exit,Total=$total WHERE Id=$id AND ExitTime IS NULL",
            ("$exit", exit.ToUnixTimeSeconds()), ("$total", total), ("$id", id)) != 1)
            throw new InvalidOperationException("Postój został już zakończony.");
    }

    public DataTable List(bool activeOnly) => db.Read("""
        SELECT Id, Registration AS [Numer rejestracyjny], VehicleType AS [Typ], SpaceNumber AS [Miejsce],
        datetime(EntryTime,'unixepoch','localtime') AS [Wjazd],
        datetime(ExitTime,'unixepoch','localtime') AS [Wyjazd],
        printf('%.2f',Rate/100.0) AS [Stawka bazowa (zł/h)],
        CASE WHEN Total IS NULL THEN '' ELSE printf('%.2f',Total/100.0) END AS [Opłata (zł)]
        FROM Sessions
        """ + (activeOnly ? " WHERE ExitTime IS NULL" : "") + " ORDER BY EntryTime DESC,Id DESC");
}

public sealed class ParkingService
{
    private readonly SessionRepository sessions;
    public ParkingService(SessionRepository sessions) => this.sessions = sessions;
    public void Enter(Vehicle vehicle, ParkingSpace space) => sessions.Start(vehicle, space, DateTimeOffset.UtcNow);
    public decimal Leave(int id)
    {
        ParkingSession session = sessions.Active(id);
        var exit = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        long total = session.CalculateTotal(exit);
        sessions.Finish(id, exit, total);
        return total / 100m;
    }
}
