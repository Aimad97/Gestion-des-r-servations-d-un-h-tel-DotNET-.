using ClosedXML.Excel;
using HotelReservation.Data.Context;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Implementations;

public class ExportExcelService(HotelDbContext db, IReservationService reservations, TimeProvider horloge) : IExportExcelService
{
    private const string FormatDate = "dd/mm/yyyy";
    private const string FormatDateHeure = "dd/mm/yyyy hh:mm";
    private const string FormatMontant = $"#,##0.00 \"{Monnaie.Symbole}\"";

    public async Task<byte[]> ExporterReservationsAsync(FiltreReservations filtre)
    {
        var liste = await reservations.RechercherReservationsAsync(filtre);

        return CreerClasseur("Réservations",
            ["N°", "Client", "E-mail", "Chambre", "Type", "Arrivée", "Départ", "Nuits", "Statut", "Prix total", "Payé", "Reste à payer", "Créée le"],
            liste.Select(r =>
            {
                var prix = CalculSejour.CalculerPrixTotal(r);
                var paye = r.Paiements.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant);
                return new XLCellValue[]
                {
                    r.Id, $"{r.Client.Prenom} {r.Client.Nom}", r.Client.Email, r.Chambre.Numero, r.Chambre.TypeChambre.Nom,
                    r.DateDebut, r.DateFin, CalculSejour.NombreNuits(r.DateDebut, r.DateFin), Libelles.De(r.Statut),
                    prix, paye, r.Statut == StatutReservation.Annulee ? 0 : Math.Max(prix - paye, 0), VersHeureLocale(r.DateCreation),
                };
            }),
            formats: new() { [6] = FormatDate, [7] = FormatDate, [10] = FormatMontant, [11] = FormatMontant, [12] = FormatMontant, [13] = FormatDateHeure });
    }

    public async Task<byte[]> ExporterClientsAsync()
    {
        var clients = await db.Clients.AsNoTracking()
            .Select(c => new { c.Id, c.Nom, c.Prenom, c.Email, c.Telephone, c.DateInscription, NombreReservations = c.Reservations.Count })
            .OrderBy(c => c.Nom).ThenBy(c => c.Prenom)
            .ToListAsync();

        return CreerClasseur("Clients",
            ["N°", "Nom", "Prénom", "E-mail", "Téléphone", "Inscrit le", "Réservations"],
            clients.Select(c => new XLCellValue[]
            {
                c.Id, c.Nom, c.Prenom, c.Email, c.Telephone ?? string.Empty, VersHeureLocale(c.DateInscription), c.NombreReservations,
            }),
            formats: new() { [6] = FormatDate });
    }

    public async Task<byte[]> ExporterPaiementsAsync(DateTime? du = null, DateTime? au = null)
    {
        var requete = db.Paiements.AsNoTracking()
            .Include(p => p.Reservation).ThenInclude(r => r.Client)
            .AsQueryable();
        if (du is DateTime debut)
        {
            var debutUtc = TimeZoneInfo.ConvertTimeToUtc(debut.Date, horloge.LocalTimeZone);
            requete = requete.Where(p => p.DatePaiement >= debutUtc);
        }
        if (au is DateTime fin)
        {
            var finUtc = TimeZoneInfo.ConvertTimeToUtc(fin.Date.AddDays(1), horloge.LocalTimeZone);
            requete = requete.Where(p => p.DatePaiement < finUtc);
        }
        var paiements = await requete.OrderByDescending(p => p.DatePaiement).ThenByDescending(p => p.Id).ToListAsync();

        return CreerClasseur("Paiements",
            ["N°", "Date", "Réservation", "Client", "Mode", "Statut", "Montant"],
            paiements.Select(p => new XLCellValue[]
            {
                p.Id, VersHeureLocale(p.DatePaiement), p.ReservationId, $"{p.Reservation.Client.Prenom} {p.Reservation.Client.Nom}",
                Libelles.De(p.ModePaiement), Libelles.De(p.Statut), p.Montant,
            }),
            formats: new() { [2] = FormatDateHeure, [7] = FormatMontant },
            // Seuls les paiements « Payé » comptent dans le total encaissé (pas les remboursés ni les échoués).
            total: (7, "Total encaissé", derniereLigne => $"SUMIF(F2:F{derniereLigne},\"{Libelles.De(StatutPaiement.Paye)}\",G2:G{derniereLigne})"));
    }

    /// <summary>Feuille unique : en-têtes en gras, filtres automatiques, volets figés et colonnes ajustées.</summary>
    /// <param name="formats">Format Excel par numéro de colonne (à partir de 1).</param>
    /// <param name="total">Ligne de total sous le tableau : colonne, libellé et formule selon la dernière ligne de données.</param>
    private static byte[] CreerClasseur(
        string nomFeuille, string[] entetes, IEnumerable<XLCellValue[]> lignes,
        Dictionary<int, string>? formats = null, (int Colonne, string Libelle, Func<int, string> Formule)? total = null)
    {
        using var classeur = new XLWorkbook();
        var feuille = classeur.Worksheets.Add(nomFeuille);

        for (var i = 0; i < entetes.Length; i++)
            feuille.Cell(1, i + 1).Value = entetes[i];

        var numeroLigne = 1;
        foreach (var ligne in lignes)
        {
            numeroLigne++;
            for (var i = 0; i < ligne.Length; i++)
                feuille.Cell(numeroLigne, i + 1).Value = ligne[i];
        }

        var entete = feuille.Range(1, 1, 1, entetes.Length);
        entete.Style.Font.Bold = true;
        entete.Style.Font.FontColor = XLColor.White;
        entete.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E79");

        foreach (var (colonne, format) in formats ?? [])
            feuille.Column(colonne).Style.NumberFormat.Format = format;

        if (numeroLigne > 1)
            feuille.Range(1, 1, numeroLigne, entetes.Length).SetAutoFilter();

        if (total is var (colonneTotal, libelle, formule) && numeroLigne > 1)
        {
            var celluleLibelle = feuille.Cell(numeroLigne + 2, colonneTotal - 1);
            celluleLibelle.Value = libelle;
            celluleLibelle.Style.Font.Bold = true;
            var celluleTotal = feuille.Cell(numeroLigne + 2, colonneTotal);
            celluleTotal.FormulaA1 = formule(numeroLigne);
            celluleTotal.Style.Font.Bold = true;
        }

        feuille.SheetView.FreezeRows(1);
        feuille.Columns().AdjustToContents(1, Math.Min(numeroLigne, 500));

        using var flux = new MemoryStream();
        classeur.SaveAs(flux);
        return flux.ToArray();
    }

    private DateTime VersHeureLocale(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), horloge.LocalTimeZone);
}
