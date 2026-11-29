namespace Politeia.Web.Services;

/// <summary>Position d'un siège sur un demi-disque de rayon 1 centré à l'origine (y vers le haut).</summary>
public readonly record struct SeatPoint(double X, double Y);

/// <summary>Placement des sièges d'un hémicycle et rayon d'un siège, dans le repère du demi-disque unité.</summary>
public sealed record HemicycleShape(IReadOnlyList<SeatPoint> Seats, double SeatRadius);

/// <summary>
/// Dispose <c>n</c> sièges en rangées concentriques, puis les ordonne de gauche à droite par angle :
/// en les attribuant dans cet ordre, chaque groupe occupe un secteur, comme dans un schéma d'hémicycle.
/// </summary>
public static class HemicycleLayout
{
    public static HemicycleShape Compute(int seats, double innerRatio = 0.4)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seats);
        if (seats == 0) return new([], 0);

        // Moins de rangées possible, à condition que l'espacement le long d'une rangée
        // ne soit pas inférieur à l'écart entre deux rangées.
        int rows = 1;
        double[] radii = [1.0];
        double gap = 1 - innerRatio;
        for (rows = 2; rows < 60; rows++)
        {
            gap = (1 - innerRatio) / (rows - 1);
            radii = [.. Enumerable.Range(0, rows).Select(i => innerRatio + gap * i)];
            if (radii.Sum(r => Capacity(r, gap)) >= seats) break;
        }

        // Répartition proportionnelle au rayon (méthode du plus fort reste), plafonnée par la capacité.
        var total = radii.Sum();
        var exact = radii.Select(r => seats * r / total).ToArray();
        var perRow = exact.Select(e => (int)Math.Floor(e)).ToArray();
        foreach (var i in Enumerable.Range(0, rows).OrderByDescending(i => exact[i] - perRow[i]))
        {
            if (perRow.Sum() >= seats) break;
            perRow[i]++;
        }

        var points = new List<(double Angle, double Radius)>(seats);
        for (var i = 0; i < rows; i++)
        {
            var k = perRow[i];
            for (var j = 0; j < k; j++)
                points.Add((k == 1 ? Math.PI / 2 : Math.PI - Math.PI * j / (k - 1), radii[i]));
        }

        var ordered = points
            .OrderByDescending(p => Math.Round(p.Angle, 9))
            .ThenBy(p => p.Radius)
            .Select(p => new SeatPoint(p.Radius * Math.Cos(p.Angle), p.Radius * Math.Sin(p.Angle)))
            .ToList();
        return new(ordered, gap * 0.4);
    }

    private static int Capacity(double radius, double spacing) => (int)Math.Floor(Math.PI * radius / spacing) + 1;
}
