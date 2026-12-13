using System.Text.Json;

namespace SatelliteOrbitDashboard;

public sealed class Satellite
{
    private const double Mu = 398600.4418;
    private const double EarthRadius = 6378.137;

    public string Name { get; }
    public string NoradId { get; }
    public double Inclination { get; }
    public double MeanMotion { get; }
    public double Eccentricity { get; }
    public double Raan { get; }
    public double ArgumentOfPerigee { get; }
    public double MeanAnomaly { get; }
    public DateTime Epoch { get; }

    public Satellite(string name, string noradId, double inclination, double periodMinutes,
        double eccentricity, double raan, double argumentOfPerigee, double meanAnomaly)
    {
        Name = name;
        NoradId = noradId;
        Inclination = inclination;
        MeanMotion = 1440.0 / periodMinutes;
        Eccentricity = eccentricity;
        Raan = raan;
        ArgumentOfPerigee = argumentOfPerigee;
        MeanAnomaly = meanAnomaly;
        Epoch = DateTime.UtcNow;
    }

    private Satellite(string name, string noradId, double inclination, double meanMotion,
        double eccentricity, double raan, double argumentOfPerigee, double meanAnomaly,
        DateTime epoch)
    {
        Name = name;
        NoradId = noradId;
        Inclination = inclination;
        MeanMotion = meanMotion;
        Eccentricity = eccentricity;
        Raan = raan;
        ArgumentOfPerigee = argumentOfPerigee;
        MeanAnomaly = meanAnomaly;
        Epoch = epoch;
    }

    public static Satellite? FromJson(JsonElement item)
    {
        try
        {
            string name = item.GetProperty("OBJECT_NAME").GetString() ?? "UNKNOWN";
            string norad = item.GetProperty("NORAD_CAT_ID").GetRawText();
            double inclination = item.GetProperty("INCLINATION").GetDouble();
            double meanMotion = item.GetProperty("MEAN_MOTION").GetDouble();
            double eccentricity = item.GetProperty("ECCENTRICITY").GetDouble();
            double raan = item.GetProperty("RA_OF_ASC_NODE").GetDouble();
            double argP = item.GetProperty("ARG_OF_PERICENTER").GetDouble();
            double meanAnomaly = item.GetProperty("MEAN_ANOMALY").GetDouble();
            string epochText = item.GetProperty("EPOCH").GetString() ?? "";
            DateTime epoch = DateTime.TryParse(epochText, out var parsed)
                ? parsed.ToUniversalTime()
                : DateTime.UtcNow;
            return new Satellite(name, norad, inclination, meanMotion, eccentricity,
                raan, argP, meanAnomaly, epoch);
        }
        catch
        {
            return null;
        }
    }

    public (double Latitude, double Longitude, double Altitude) GetPosition(DateTime utc)
    {
        double n = MeanMotion * 2.0 * Math.PI / 86400.0;
        double elapsed = (utc - Epoch).TotalSeconds;
        double m = DegreesToRadians(MeanAnomaly) + n * elapsed;
        m = NormalizeRadians(m);

        double eccentricAnomaly = m;
        for (int i = 0; i < 8; i++)
        {
            eccentricAnomaly -= (eccentricAnomaly - Eccentricity * Math.Sin(eccentricAnomaly) - m)
                                / (1.0 - Eccentricity * Math.Cos(eccentricAnomaly));
        }

        double a = Math.Pow(Mu / (n * n), 1.0 / 3.0);
        double xOrb = a * (Math.Cos(eccentricAnomaly) - Eccentricity);
        double yOrb = a * Math.Sqrt(1.0 - Eccentricity * Eccentricity) * Math.Sin(eccentricAnomaly);

        double o = DegreesToRadians(Raan);
        double w = DegreesToRadians(ArgumentOfPerigee);
        double inclinationAngle = DegreesToRadians(Inclination);

        double cosO = Math.Cos(o), sinO = Math.Sin(o);
        double cosW = Math.Cos(w), sinW = Math.Sin(w);
        double cosI = Math.Cos(inclinationAngle), sinI = Math.Sin(inclinationAngle);
        double x = (cosO * cosW - sinO * sinW * cosI) * xOrb
                 + (-cosO * sinW - sinO * cosW * cosI) * yOrb;
        double y = (sinO * cosW + cosO * sinW * cosI) * xOrb
                 + (-sinO * sinW + cosO * cosW * cosI) * yOrb;
        double z = (sinW * sinI) * xOrb + (cosW * sinI) * yOrb;

        double radius = Math.Sqrt(x * x + y * y + z * z);
        double lat = Math.Asin(z / radius);
        double lon = Math.Atan2(y, x);

        double julianDays = utc.ToOADate() + 2415018.5;
        double sidereal = NormalizeRadians(DegreesToRadians(280.46061837 +
                                                           360.98564736629 * (julianDays - 2451545.0)));
        lon -= sidereal;
        while (lon > Math.PI) lon -= 2 * Math.PI;
        while (lon < -Math.PI) lon += 2 * Math.PI;

        return (RadiansToDegrees(lat), RadiansToDegrees(lon), radius - EarthRadius);
    }

    private static double NormalizeRadians(double value)
    {
        while (value > 2 * Math.PI) value -= 2 * Math.PI;
        while (value < 0) value += 2 * Math.PI;
        return value;
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
    private static double RadiansToDegrees(double radians) => radians * 180.0 / Math.PI;
}
