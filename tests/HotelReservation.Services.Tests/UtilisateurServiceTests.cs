using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Models;
using HotelReservation.Services.Tests.Outils;

namespace HotelReservation.Services.Tests;

public class UtilisateurServiceTests : BaseDeTest
{
    [Fact]
    public async Task CreerUtilisateur_PuisSeConnecter()
    {
        var employe = await Utilisateurs.CreerUtilisateurAsync(
            new NouvelUtilisateur("Zahir", "Abderrahman", "Abderrahman@Hotel.fr", "Reception1", RoleUtilisateur.Employe));

        var connecte = await Utilisateurs.SeConnecterAsync("abderrahman@hotel.fr", "Reception1");

        Assert.Equal(employe.Id, connecte?.Id);
        Assert.Equal(RoleUtilisateur.Employe, connecte?.Role);
        Assert.Null(await Utilisateurs.SeConnecterAsync("abderrahman@hotel.fr", "reception1"));
    }

    [Fact]
    public async Task LeDernierAdministrateurNePeutNiEtreSupprimeNiRetrograde()
    {
        var admin = await AjouterUtilisateurAsync("admin@hotel.fr", RoleUtilisateur.Administrateur);

        await Assert.ThrowsAsync<RegleMetierException>(() => Utilisateurs.SupprimerUtilisateurAsync(admin.Id));
        await Assert.ThrowsAsync<RegleMetierException>(() => Utilisateurs.ModifierRoleAsync(admin.Id, RoleUtilisateur.Employe));

        // Avec un second administrateur, c'est possible.
        await AjouterUtilisateurAsync("admin2@hotel.fr", RoleUtilisateur.Administrateur);
        await Utilisateurs.SupprimerUtilisateurAsync(admin.Id);
        Assert.Single(await Utilisateurs.ListerUtilisateursAsync());
    }

    [Fact]
    public async Task ReinitialiserMotDePasse_RemplaceLAncien()
    {
        var employe = await AjouterUtilisateurAsync("abderrahman@hotel.fr", RoleUtilisateur.Employe);

        await Utilisateurs.ReinitialiserMotDePasseAsync(employe.Id, "Nouveau789");

        Assert.NotNull(await Utilisateurs.SeConnecterAsync("abderrahman@hotel.fr", "Nouveau789"));
        Assert.Null(await Utilisateurs.SeConnecterAsync("abderrahman@hotel.fr", "motdepasse1"));
    }
}
