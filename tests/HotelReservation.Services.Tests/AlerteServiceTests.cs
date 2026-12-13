using HotelReservation.Services.Tests.Outils;

namespace HotelReservation.Services.Tests;

public class AlerteServiceTests : BaseDeTest
{
    [Fact]
    public async Task MarquerCommeLue_RetireLAlerteDesNonLues()
    {
        var premiere = await Alertes.CreerAlerteAsync("Test", "Première");
        Horloge.Maintenant = Horloge.Maintenant.AddMinutes(5);
        await Alertes.CreerAlerteAsync("Test", "Seconde");

        Assert.Equal(2, await Alertes.CompterNonLuesAsync());
        Assert.Equal(["Seconde", "Première"], (await Alertes.ConsulterAlertesAsync()).Select(a => a.Message));

        await Alertes.MarquerCommeLueAsync(premiere.Id);

        Assert.Equal(1, await Alertes.CompterNonLuesAsync());
        Assert.Equal(["Seconde"], (await Alertes.ConsulterAlertesAsync(nonLuesSeulement: true)).Select(a => a.Message));
    }

    [Fact]
    public async Task MarquerToutesCommeLues()
    {
        await Alertes.CreerAlerteAsync("Test", "A");
        await Alertes.CreerAlerteAsync("Test", "B");

        await Alertes.MarquerToutesCommeLuesAsync();

        Assert.Equal(0, await Alertes.CompterNonLuesAsync());
    }

    [Fact]
    public async Task CreerAlerte_TronqueUnMessageTropLong()
    {
        var alerte = await Alertes.CreerAlerteAsync("Test", new string('x', 800));

        Assert.Equal(500, alerte.Message.Length);
    }
}
