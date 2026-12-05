# Gestion des réservations d'un hôtel (.NET)

L'hôtel a besoin d'un système unifié pour gérer ses réservations, ses chambres et ses clients, et pour permettre aux clients de réserver en ligne. L'application remplace une gestion manuelle (papier/tableur) par un outil numérique fiable, traçable et rapide.

Application en .NET 10 (LTS) : un back office pour les administrateurs et employés, et un site web pour les clients.

## Structure de la solution

| Projet | Type | Rôle |
|---|---|---|
| `HotelReservation.Data` | Bibliothèque de classes | Entités (Utilisateur, Client, TypeChambre, Chambre, Reservation, Paiement, Alerte), énumérations, `DbContext` EF Core et migrations |
| `HotelReservation.Services` | Bibliothèque de classes | Logique métier : réservations, disponibilité, paiements, QR code, bon PDF, e-mails, import/export |
| `HotelReservation.BackOffice` | ASP.NET Core MVC | Gestion administrative (administrateur, employé / réceptionniste) |
| `HotelReservation.WebClient` | ASP.NET Core MVC | Réservation en ligne pour les clients |

Références : `Services → Data`, `BackOffice → Services, Data`, `WebClient → Services, Data`.

```
HotelReservation.sln
src/
  HotelReservation.Data/        Entities/ Enums/ Context/ Migrations/
  HotelReservation.Services/    Interfaces/ Implementations/
  HotelReservation.BackOffice/
  HotelReservation.WebClient/
```

## Dépendances NuGet

| Projet | Paquets | Usage |
|---|---|---|
| Data | `Microsoft.EntityFrameworkCore`, `.SqlServer`, `.Tools` (10.0.x) | ORM, SQL Server, commandes de migration |
| Services | `QRCoder` | Générer le QR code d'une réservation |
| Services | `QuestPDF` | Générer le bon de réservation PDF |
| Services | `MailKit` | Envoyer l'e-mail de confirmation |
| Services | `BCrypt.Net-Next` | Hacher les mots de passe |
| Services | `ClosedXML` | Importer / exporter les données (Excel) |
| BackOffice, WebClient | `Microsoft.EntityFrameworkCore.Design` | Outils EF Core au démarrage |

QuestPDF demande de déclarer la licence au démarrage (`QuestPDF.Settings.License = LicenseType.Community;`), gratuite pour les projets étudiants.

## Prérequis

- SDK .NET 10 (`dotnet --list-sdks`)
- SQL Server LocalDB (installé avec Visual Studio) ou une autre instance SQL Server
- Outil EF Core : `dotnet tool install --global dotnet-ef`

## Démarrage

```bash
dotnet restore
dotnet build
dotnet run --project src/HotelReservation.BackOffice
dotnet run --project src/HotelReservation.WebClient
```

La chaîne de connexion `HotelReservationDb` se trouve dans `appsettings.json` des deux projets web.

## Avancement

- [x] 1. Initialiser le dépôt GitHub et la solution .NET (Data / Services / BackOffice / WebClient)
