using HotelReservation.WebClient.Infrastructure;

namespace HotelReservation.WebClient.Tests;

public class PaiementEnLigneTests
{
    private static readonly DateTime Aujourdhui = new(2026, 6, 15);

    [Theory]
    [InlineData("4242 4242 4242 4242", true)]
    [InlineData("4242-4242-4242-4242", true)]
    [InlineData("5555555555554444", true)]
    [InlineData("4242 4242 4242 4241", false)] // clé de Luhn fausse
    [InlineData("4242 42a2 4242 4242", false)]
    [InlineData("424242", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void NumeroCarteValide(string? numero, bool attendu)
        => Assert.Equal(attendu, PaiementEnLigne.NumeroCarteValide(numero));

    [Theory]
    [InlineData("06/26", true)]  // valable jusqu'à la fin du mois en cours
    [InlineData("05/26", false)]
    [InlineData("12/2030", true)]
    [InlineData("13/27", false)]
    [InlineData("1227", false)]
    [InlineData(null, false)]
    public void ExpirationValide(string? expiration, bool attendu)
        => Assert.Equal(attendu, PaiementEnLigne.ExpirationValide(expiration, Aujourdhui));

    [Theory]
    [InlineData("123", true)]
    [InlineData("1234", true)]
    [InlineData("12", false)]
    [InlineData("12a", false)]
    public void CryptogrammeValide(string cryptogramme, bool attendu)
        => Assert.Equal(attendu, PaiementEnLigne.CryptogrammeValide(cryptogramme));

    [Fact]
    public void Masquer_GardeLesQuatreDerniersChiffres()
        => Assert.Equal("•••• 4242", PaiementEnLigne.Masquer("4242 4242 4242 4242"));
}
