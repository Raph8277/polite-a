using Politeia.Web.Services;

namespace Politeia.Tests;

public class HemicycleLayoutTests
{
    [Theory]
    [InlineData(577)]
    [InlineData(348)]
    [InlineData(9)]
    [InlineData(1)]
    public void Un_point_par_siege_sans_chevauchement(int seats)
    {
        var shape = HemicycleLayout.Compute(seats);

        Assert.Equal(seats, shape.Seats.Count);
        Assert.All(shape.Seats, p => Assert.InRange(p.Y, -1e-9, 1 + 1e-9));
        var minDistance = shape.Seats.SelectMany((a, i) => shape.Seats.Skip(i + 1).Select(b => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2))))
            .DefaultIfEmpty(double.MaxValue).Min();
        Assert.True(minDistance >= 2 * shape.SeatRadius, $"Sièges qui se chevauchent : {minDistance} < {2 * shape.SeatRadius}");
    }

    [Fact]
    public void Les_sieges_sont_ordonnes_de_gauche_a_droite()
    {
        var angles = HemicycleLayout.Compute(577).Seats.Select(p => Math.Atan2(p.Y, p.X)).ToList();
        Assert.Equal(angles.OrderByDescending(a => a), angles, new ToleranceComparer());
    }

    [Fact]
    public void Aucun_siege() => Assert.Empty(HemicycleLayout.Compute(0).Seats);

    private sealed class ToleranceComparer : IEqualityComparer<double>
    {
        public bool Equals(double x, double y) => Math.Abs(x - y) < 1e-6;
        public int GetHashCode(double obj) => 0;
    }
}
