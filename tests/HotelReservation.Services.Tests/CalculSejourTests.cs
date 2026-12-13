using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Implementations;

namespace HotelReservation.Services.Tests;

public class CalculSejourTests
{
    private static readonly DateTime Aujourdhui = new(2026, 6, 1);

    [Fact]
    public void NombreNuits_IgnoreLesHeures()
    {
        var nuits = CalculSejour.NombreNuits(new DateTime(2026, 6, 10, 15, 0, 0), new DateTime(2026, 6, 13, 9, 0, 0));
        Assert.Equal(3, nuits);
    }

    [Fact]
    public void CalculerPrixTotal_MultipliePrixParNuitParNombreDeNuits()
    {
        var prix = CalculSejour.CalculerPrixTotal(89.50m, new DateTime(2026, 6, 10), new DateTime(2026, 6, 14));
        Assert.Equal(358.00m, prix);
    }

    [Fact]
    public void ValiderPeriode_RetireLHeure()
    {
        var (debut, fin) = CalculSejour.ValiderPeriode(Aujourdhui.AddHours(18), Aujourdhui.AddDays(2).AddHours(8), Aujourdhui);
        Assert.Equal(Aujourdhui, debut);
        Assert.Equal(Aujourdhui.AddDays(2), fin);
    }

    [Theory]
    [InlineData(5, 5)]  // départ le jour de l'arrivée
    [InlineData(5, 3)]  // départ avant l'arrivée
    [InlineData(-1, 2)] // arrivée dans le passé
    public void ValiderPeriode_RefuseLesPeriodesInvalides(int jourDebut, int jourFin)
    {
        Assert.Throws<RegleMetierException>(() =>
            CalculSejour.ValiderPeriode(Aujourdhui.AddDays(jourDebut), Aujourdhui.AddDays(jourFin), Aujourdhui));
    }
}
