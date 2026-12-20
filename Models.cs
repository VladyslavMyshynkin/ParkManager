namespace ParkManager;

public abstract class Vehicle
{
    public int Id { get; }
    public string Registration { get; }
    public abstract string Type { get; }

    protected Vehicle(int id, string registration)
    {
        Id = id;
        Registration = registration.Trim().ToUpperInvariant();
        if (Registration.Length == 0 || Registration.Length > 20)
            throw new ArgumentException("Podaj numer rejestracyjny (1–20 znaków).");
    }

    public abstract decimal CalculateFee(TimeSpan duration, decimal hourlyRate);
    protected static decimal StartedHours(TimeSpan duration) =>
        Math.Max(1m, (decimal)Math.Ceiling(duration.TotalHours));

    public override string ToString() => $"{Registration} ({Type})";

    public static Vehicle Create(int id, string registration, string type) => type switch
    {
        "Samochód" => new Car(id, registration),
        "Motocykl" => new Motorcycle(id, registration),
        "Bus" => new Van(id, registration),
        _ => throw new ArgumentException("Nieznany typ pojazdu.")
    };
}

public sealed class Car : Vehicle
{
    public Car(int id, string registration) : base(id, registration) { }
    public override string Type => "Samochód";
    public override decimal CalculateFee(TimeSpan duration, decimal hourlyRate) =>
        StartedHours(duration) * hourlyRate;
}

public sealed class Motorcycle : Vehicle
{
    public Motorcycle(int id, string registration) : base(id, registration) { }
    public override string Type => "Motocykl";
    public override decimal CalculateFee(TimeSpan duration, decimal hourlyRate) =>
        StartedHours(duration) * hourlyRate * 0.5m;
}

public sealed class Van : Vehicle
{
    public Van(int id, string registration) : base(id, registration) { }
    public override string Type => "Bus";
    public override decimal CalculateFee(TimeSpan duration, decimal hourlyRate) =>
        StartedHours(duration) * hourlyRate * 1.5m;
}

public sealed class ParkingSpace
{
    public int Id { get; }
    public string Number { get; }
    public ParkingSpace(int id, string number)
    {
        Id = id;
        Number = number.Trim().ToUpperInvariant();
        if (Number.Length == 0 || Number.Length > 12)
            throw new ArgumentException("Podaj numer miejsca (1–12 znaków).");
    }
    public override string ToString() => Number;
}

public sealed class Tariff
{
    public decimal HourlyRate { get; }
    public Tariff(decimal hourlyRate)
    {
        if (hourlyRate <= 0 || hourlyRate > 1000 || decimal.Round(hourlyRate, 2) != hourlyRate)
            throw new ArgumentException("Stawka musi wynosić od 0,01 do 1000 zł, maksymalnie dwa miejsca po przecinku.");
        HourlyRate = hourlyRate;
    }
    public long Grosze => (long)(HourlyRate * 100);
}

public sealed class ParkingSession
{
    public int Id { get; }
    public Vehicle Vehicle { get; }
    public DateTimeOffset Entry { get; }
    public Tariff Tariff { get; }
    public ParkingSession(int id, Vehicle vehicle, DateTimeOffset entry, Tariff tariff)
    {
        Id = id;
        Vehicle = vehicle;
        Entry = entry;
        Tariff = tariff;
    }
    public long CalculateTotal(DateTimeOffset exit)
    {
        if (exit < Entry) throw new ArgumentException("Wyjazd nie może poprzedzać wjazdu.");
        return (long)decimal.Round(Vehicle.CalculateFee(exit - Entry, Tariff.HourlyRate) * 100,
            0, MidpointRounding.AwayFromZero);
    }
}
