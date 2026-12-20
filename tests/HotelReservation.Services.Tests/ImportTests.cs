using System.Text;
using ClosedXML.Excel;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Models;
using HotelReservation.Services.Tests.Outils;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Tests;

/// <summary>Import Excel / CSV des clients et des types de chambres, export CSV.</summary>
public class ImportTests : BaseDeTest
{
    private ImportService Import => new(Db, Clients, TypesChambre);

    private static MemoryStream Csv(string texte) => new([.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(texte)]);

    private static MemoryStream Excel(params object[][] lignes)
    {
        using var classeur = new XLWorkbook();
        var feuille = classeur.Worksheets.Add("Feuille");
        for (var i = 0; i < lignes.Length; i++)
            for (var j = 0; j < lignes[i].Length; j++)
                feuille.Cell(i + 1, j + 1).Value = XLCellValue.FromObject(lignes[i][j]);
        var flux = new MemoryStream();
        classeur.SaveAs(flux);
        flux.Position = 0;
        return flux;
    }

    [Fact]
    public async Task ImporterClients_Csv_AjouteLesNouveauxEtIgnoreLesDoublons()
    {
        await Clients.CreerCompteAsync(new InscriptionClient("Deja", "La", "deja@exemple.ma", null, "Client1234"));
        var csv = "Nom;Prénom;E-mail;Téléphone\r\nAlaoui;Sara;sara@exemple.ma;0611223344\r\nDeja;La;DEJA@exemple.ma;\r\n\"El Amrani\";\"Omar\";omar@exemple.ma;\r\n";

        var resultat = await Import.ImporterClientsAsync(Csv(csv), "clients.csv");

        Assert.Equal(2, resultat.Ajoutes);
        Assert.Equal(1, resultat.Ignores);
        Assert.Empty(resultat.Erreurs);
        var sara = await NouveauContexte().Clients.SingleAsync(c => c.Email == "sara@exemple.ma");
        Assert.Equal("Sara", sara.Prenom);
        Assert.Equal("0611223344", sara.Telephone);
        Assert.False(string.IsNullOrEmpty(sara.MotDePasseHash));
    }

    [Fact]
    public async Task ImporterClients_Excel_SignaleLesLignesInvalides()
    {
        var fichier = Excel(
            ["Nom", "Prénom", "E-mail"],
            ["Bennani", "Yasmine", "yasmine@exemple.ma"],
            ["Sans", "Mail", ""],
            ["Faux", "Mail", "pas-un-email"]);

        var resultat = await Import.ImporterClientsAsync(fichier, "clients.xlsx");

        Assert.Equal(1, resultat.Ajoutes);
        Assert.Equal(2, resultat.Erreurs.Count);
        Assert.Contains("Ligne 3", resultat.Erreurs[0]);
        Assert.Contains("Ligne 4", resultat.Erreurs[1]);
    }

    [Fact]
    public async Task ImporterTypes_CsvVirgule_LitLesPrixAvecDh()
    {
        await AjouterTypeAsync("Double", 650m, 2);
        var csv = "Nom,Description,Prix / nuit,Capacité\nSuite Royale,\"Grande suite, vue sur l'Atlas\",\"2 500,00 DH\",4\nDouble,Existe déjà,650,2\nMauvais,Prix faux,abc,2\n";

        var resultat = await Import.ImporterTypesChambreAsync(Csv(csv), "types.csv");

        Assert.Equal(1, resultat.Ajoutes);
        Assert.Equal(1, resultat.Ignores);
        Assert.Single(resultat.Erreurs);
        var suite = await NouveauContexte().TypesChambre.SingleAsync(t => t.Nom == "Suite Royale");
        Assert.Equal(2500m, suite.PrixParNuit);
        Assert.Equal(4, suite.Capacite);
        Assert.Equal("Grande suite, vue sur l'Atlas", suite.Description);
    }

    [Fact]
    public async Task Importer_RefuseLesColonnesManquantesEtLesAutresFormats()
    {
        var sansEmail = await Assert.ThrowsAsync<RegleMetierException>(() =>
            Import.ImporterClientsAsync(Csv("Nom;Prénom\nA;B\n"), "clients.csv"));
        Assert.Contains("email", sansEmail.Message);

        await Assert.ThrowsAsync<RegleMetierException>(() =>
            Import.ImporterClientsAsync(new MemoryStream([1, 2, 3]), "clients.pdf"));
    }

    [Fact]
    public async Task ExportClients_PuisImport_DonneLeMemeFichierEnCsv()
    {
        await Clients.CreerCompteAsync(new InscriptionClient("Alaoui", "Sara", "sara@exemple.ma", "0611223344", "Client1234"));

        var csv = Encoding.UTF8.GetString(ExportCsv.DepuisExcel(await ExportsExcel.ExporterClientsAsync()));

        Assert.StartsWith("\uFEFFN°;Nom;Prénom;E-mail;Téléphone", csv);
        Assert.Contains("Alaoui;Sara;sara@exemple.ma;0611223344", csv);

        // Le CSV exporté se réimporte directement : le client existe déjà, il est ignoré.
        var resultat = await Import.ImporterClientsAsync(Csv(csv.TrimStart('\uFEFF')), "clients.csv");
        Assert.Equal(0, resultat.Ajoutes);
        Assert.Equal(1, resultat.Ignores);
    }
}
