using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using HotelReservation.Services.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HotelReservation.Services.Implementations;

/// <summary>
/// Reçus et bons de réservation en PDF. La licence QuestPDF « Community » (gratuite pour un projet étudiant)
/// est déclarée dans le constructeur statique.
/// </summary>
public class DocumentPdfService(
    HotelDbContext db,
    IQrCodeService qrCodes,
    IOptions<HotelOptions> options,
    TimeProvider horloge) : IDocumentPdfService
{
    private const string CouleurPrincipale = "#1F4E79";

    static DocumentPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private HotelOptions Hotel => options.Value;

    public async Task<byte[]> GenererRecuPaiementAsync(int paiementId)
    {
        var paiement = await db.Paiements.AsNoTracking()
            .Include(p => p.Reservation).ThenInclude(r => r.Client)
            .Include(p => p.Reservation).ThenInclude(r => r.Chambre).ThenInclude(c => c.TypeChambre)
            .FirstOrDefaultAsync(p => p.Id == paiementId)
            ?? throw new EntiteIntrouvableException("Paiement", paiementId);

        if (paiement.Statut is not (StatutPaiement.Paye or StatutPaiement.Rembourse))
            throw new RegleMetierException("Un reçu ne peut être édité que pour un paiement réussi ou remboursé.");

        var reservation = paiement.Reservation;
        var prixTotal = PrixTotal(reservation);
        var totalPaye = (await db.Paiements
                .Where(p => p.ReservationId == reservation.Id && p.Statut == StatutPaiement.Paye)
                .Select(p => p.Montant)
                .ToListAsync())
            .Sum();
        var solde = Math.Max(prixTotal - totalPaye, 0);

        return Document.Create(document => document.Page(page =>
        {
            MettreEnPage(page, $"Reçu de paiement n°{paiement.Id:D6}");

            page.Content().PaddingVertical(15).Column(colonne =>
            {
                colonne.Spacing(14);
                colonne.Item().Element(c => BlocClient(c, reservation.Client));
                colonne.Item().Element(c => BlocSejour(c, reservation, prixTotal));

                colonne.Item().Text("Paiement").Bold().FontSize(13).FontColor(CouleurPrincipale);
                colonne.Item().Table(table =>
                {
                    table.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });
                    Ligne(table, "Date du paiement", Formats.Date(VersHeureLocale(paiement.DatePaiement)) + " " + VersHeureLocale(paiement.DatePaiement).ToString("HH:mm"));
                    Ligne(table, "Mode de paiement", Libelles.De(paiement.ModePaiement));
                    Ligne(table, "Statut", Libelles.De(paiement.Statut));
                    Ligne(table, "Montant", Formats.Prix(paiement.Montant), gras: true);
                });

                colonne.Item().Text("Récapitulatif de la réservation").Bold().FontSize(13).FontColor(CouleurPrincipale);
                colonne.Item().Table(table =>
                {
                    table.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });
                    Ligne(table, "Prix total du séjour", Formats.Prix(prixTotal));
                    Ligne(table, "Total payé", Formats.Prix(totalPaye));
                    Ligne(table, "Reste à payer", Formats.Prix(solde), gras: true);
                });

                if (paiement.Statut == StatutPaiement.Rembourse)
                    colonne.Item().Background(Colors.Orange.Lighten4).Padding(8)
                        .Text("Ce paiement a été remboursé.").FontColor(Colors.Orange.Darken4);
            });
        })).GeneratePdf();
    }

    public async Task<byte[]> GenererBonReservationAsync(int reservationId)
    {
        var reservation = await db.Reservations.AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c.TypeChambre)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new EntiteIntrouvableException("Réservation", reservationId);

        if (reservation.Statut is not (StatutReservation.Confirmee or StatutReservation.Terminee) || string.IsNullOrEmpty(reservation.QrCodeData))
            throw new RegleMetierException("Le bon de réservation n'est disponible que pour une réservation confirmée.");

        var prixTotal = PrixTotal(reservation);
        var totalPaye = reservation.Paiements.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant);
        var qrCode = qrCodes.GenererPng(reservation.QrCodeData);

        return Document.Create(document => document.Page(page =>
        {
            MettreEnPage(page, $"Bon de réservation n°{reservation.Id:D6}");

            page.Content().PaddingVertical(15).Column(colonne =>
            {
                colonne.Spacing(14);
                colonne.Item().Row(ligne =>
                {
                    ligne.RelativeItem().Column(c =>
                    {
                        c.Spacing(14);
                        c.Item().Element(e => BlocClient(e, reservation.Client));
                        c.Item().Text($"Statut : {Libelles.De(reservation.Statut)}").Bold();
                    });
                    ligne.ConstantItem(140).Column(c =>
                    {
                        c.Item().Image(qrCode);
                        c.Item().AlignCenter().Text("À présenter à la réception").FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                });

                colonne.Item().Element(c => BlocSejour(c, reservation, prixTotal));

                colonne.Item().Table(table =>
                {
                    table.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });
                    Ligne(table, "Total payé", Formats.Prix(totalPaye));
                    Ligne(table, "Reste à payer", Formats.Prix(Math.Max(prixTotal - totalPaye, 0)), gras: true);
                });

                colonne.Item().Text("Arrivée à partir de 14 h, départ avant 11 h. Pièce d'identité demandée à l'arrivée.")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
            });
        })).GeneratePdf();
    }

    private void MettreEnPage(PageDescriptor page, string titre)
    {
        page.Size(PageSizes.A4);
        page.Margin(2, Unit.Centimetre);
        page.DefaultTextStyle(t => t.FontSize(10.5f));

        page.Header().BorderBottom(1).BorderColor(CouleurPrincipale).PaddingBottom(8).Row(ligne =>
        {
            ligne.RelativeItem().Column(c =>
            {
                c.Item().Text(Hotel.Nom).Bold().FontSize(18).FontColor(CouleurPrincipale);
                foreach (var info in new[] { Hotel.Adresse, Hotel.Telephone, Hotel.Email }.Where(i => !string.IsNullOrWhiteSpace(i)))
                    c.Item().Text(info).FontSize(9).FontColor(Colors.Grey.Darken1);
            });
            ligne.RelativeItem().AlignRight().Column(c =>
            {
                c.Item().AlignRight().Text(titre).Bold().FontSize(13);
                c.Item().AlignRight().Text($"Édité le {Formats.Date(horloge.GetLocalNow().DateTime)}").FontSize(9).FontColor(Colors.Grey.Darken1);
            });
        });

        page.Footer().AlignCenter().Text(t =>
        {
            t.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
            t.Span($"{Hotel.Nom} — document généré automatiquement — page ");
            t.CurrentPageNumber();
        });
    }

    private static void BlocClient(IContainer conteneur, Client client)
        => conteneur.Column(c =>
        {
            c.Item().Text("Client").Bold().FontSize(13).FontColor(CouleurPrincipale);
            c.Item().Text($"{client.Prenom} {client.Nom}");
            c.Item().Text(client.Email);
            if (!string.IsNullOrWhiteSpace(client.Telephone))
                c.Item().Text(client.Telephone);
        });

    private static void BlocSejour(IContainer conteneur, Reservation reservation, decimal prixTotal)
        => conteneur.Column(c =>
        {
            c.Spacing(4);
            c.Item().Text($"Séjour — réservation n°{reservation.Id:D6}").Bold().FontSize(13).FontColor(CouleurPrincipale);
            c.Item().Table(table =>
            {
                table.ColumnsDefinition(col => { col.RelativeColumn(); col.RelativeColumn(); });
                var type = reservation.Chambre.TypeChambre;
                Ligne(table, "Chambre", $"{reservation.Chambre.Numero} ({type.Nom}, {type.Capacite} pers.)");
                Ligne(table, "Arrivée", Formats.Date(reservation.DateDebut));
                Ligne(table, "Départ", Formats.Date(reservation.DateFin));
                var nuits = CalculSejour.NombreNuits(reservation.DateDebut, reservation.DateFin);
                Ligne(table, "Nuits", $"{nuits} × {Formats.Prix(reservation.PrixParNuit)}");
                Ligne(table, "Prix total", Formats.Prix(prixTotal), gras: true);
            });
        });

    private static void Ligne(TableDescriptor table, string libelle, string valeur, bool gras = false)
    {
        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).Text(libelle).FontColor(Colors.Grey.Darken2);
        var texte = table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).AlignRight().Text(valeur);
        if (gras)
            texte.Bold();
    }

    private DateTime VersHeureLocale(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), horloge.LocalTimeZone);

    private static decimal PrixTotal(Reservation reservation)
        => CalculSejour.CalculerPrixTotal(reservation);
}
