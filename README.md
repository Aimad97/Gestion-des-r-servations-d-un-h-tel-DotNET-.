# Gestion des réservations d'un hôtel (.NET)

L'hôtel a besoin d'un système unifié pour gérer ses réservations, ses chambres et ses clients, et pour permettre aux clients de réserver en ligne. L'application remplace une gestion manuelle (papier/tableur) par un outil numérique fiable, traçable et rapide.

Application en .NET 10 (LTS) : un back-office de bureau (WPF) pour les administrateurs et employés, et un site web (ASP.NET Core MVC) pour les clients, conformément au cahier des charges (« WPF ou WinUI pour la partie Back-office (Desktop) », « ASP.Net Core MVC pour la partie Front-office (Web) »).

## Structure de la solution

| Projet | Type | Rôle |
|---|---|---|
| `HotelReservation.Data` | Bibliothèque de classes | Entités (Utilisateur, Client, TypeChambre, Chambre, Reservation, Paiement, Alerte), énumérations, `DbContext` EF Core et migrations |
| `HotelReservation.Services` | Bibliothèque de classes | Logique métier : réservations, disponibilité, paiements, QR code, bon PDF, e-mails, import/export |
| `HotelReservation.BackOffice.Wpf` | WPF (.NET 10, MVVM) | **Back-office de bureau** : gestion administrative (administrateur, employé / réceptionniste) |
| `HotelReservation.BackOffice` | ASP.NET Core MVC | Ancienne version web du back-office, conservée (mêmes fonctions) |
| `HotelReservation.WebClient` | ASP.NET Core MVC | Réservation en ligne pour les clients |

Références : `Services → Data`, `BackOffice.Wpf → Services, Data`, `BackOffice → Services, Data`, `WebClient → Services, Data`.

```
HotelReservation.sln
src/
  HotelReservation.Data/        Entities/ Enums/ Context/ Migrations/
  HotelReservation.Services/    Interfaces/ Implementations/ Models/ Exceptions/ Options/
  HotelReservation.BackOffice.Wpf/ Views/ ViewModels/ Infrastructure/ Themes/
  HotelReservation.BackOffice/
  HotelReservation.WebClient/
tests/
  HotelReservation.Services.Tests/   tests unitaires xUnit de la couche métier
  HotelReservation.WebClient.Tests/  tests d'intégration du site client (pages, formulaires, cookies)
```

## Dépendances NuGet

| Projet | Paquets | Usage |
|---|---|---|
| Data | `Microsoft.EntityFrameworkCore`, `.Relational`, `.Tools` (10.0.x), `MySql.EntityFrameworkCore` (10.0.x, fournisseur officiel Oracle) | ORM, MySQL, commandes de migration |
| Services | `QRCoder` | Générer le QR code d'une réservation |
| Services | `QuestPDF` | Générer le bon de réservation PDF |
| Services | `MailKit` | Envoyer l'e-mail de confirmation |
| Services | `BCrypt.Net-Next` | Hacher les mots de passe |
| Services | `ClosedXML` | Importer / exporter les données (Excel) |
| BackOffice, WebClient | `Microsoft.EntityFrameworkCore.Design` | Outils EF Core au démarrage |
| BackOffice.Wpf | `CommunityToolkit.Mvvm` | MVVM : `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`, validation |
| BackOffice.Wpf | `Microsoft.Extensions.Hosting` | Configuration (appsettings.json) et injection de dépendances |
| BackOffice.Wpf | `Serilog.Extensions.Hosting`, `Serilog.Sinks.File`, `Serilog.Settings.Configuration` | Fichiers logs |

QuestPDF demande de déclarer la licence au démarrage (`QuestPDF.Settings.License = LicenseType.Community;`), gratuite pour les projets étudiants.

## Prérequis

- SDK .NET 10 (`dotnet --list-sdks`)
- MySQL Server 8.0 (service Windows `MySQL80`, port 3306) ; MySQL Workbench est pratique pour consulter la base
- Outil EF Core : déclaré dans `dotnet-tools.json`, installez-le avec `dotnet tool restore`

## Démarrage

```bash
dotnet restore
dotnet build
dotnet run --project src/HotelReservation.BackOffice.Wpf   # back-office de bureau (Windows)
dotnet run --project src/HotelReservation.WebClient
```

### Configurer MySQL

La chaîne de connexion `HotelReservationDb` se trouve dans `appsettings.json` des deux projets web
(`src/HotelReservation.BackOffice` et `src/HotelReservation.WebClient`) :

```json
"HotelReservationDb": "Server=localhost;Port=3306;Database=hotel_reservation;User=root;Password=VotreMotDePasse;"
```

Remplacez `VotreMotDePasse` par le mot de passe de l'utilisateur `root` choisi à l'installation de MySQL
(ou utilisez un autre utilisateur MySQL qui a le droit de créer une base). Pour ne pas mettre le mot de passe
dans le dépôt, vous pouvez plutôt le garder dans les secrets utilisateur :

```bash
dotnet user-secrets init --project src/HotelReservation.BackOffice
dotnet user-secrets set "ConnectionStrings:HotelReservationDb" "Server=localhost;Port=3306;Database=hotel_reservation;User=root;Password=VotreMotDePasse;" --project src/HotelReservation.BackOffice
```

(même chose pour `src/HotelReservation.WebClient`). La base `hotel_reservation` est créée automatiquement au premier
démarrage du BackOffice : il suffit que le service MySQL soit lancé.

## Base de données

Le modèle EF Core suit le diagramme de classes : `Utilisateur`, `Client`, `TypeChambre`, `Chambre`, `Reservation`, `Paiement`, `Alerte`, et les énumérations `RoleUtilisateur`, `StatutReservation`, `ModePaiement`, `StatutPaiement` (stockées en texte).

Créer la base, au choix :

- lancer le BackOffice : il applique automatiquement les migrations au démarrage ;
- ou en ligne de commande (les commandes `dotnet ef` lisent la chaîne de connexion dans la variable d'environnement `HOTEL_DB_CONNECTION`) :

```powershell
dotnet tool restore
$env:HOTEL_DB_CONNECTION = "Server=localhost;Port=3306;Database=hotel_reservation;User=root;Password=VotreMotDePasse;"
dotnet ef database update -p src/HotelReservation.Data -s src/HotelReservation.BackOffice
```

- ou exécuter le script `database/InitialCreate.sql` dans MySQL Workbench (File > Open SQL Script, puis Execute) :
  il crée la base `hotel_reservation` et ses tables.

Ajouter une migration après une modification des entités :

```bash
dotnet ef migrations add NomDeLaMigration -p src/HotelReservation.Data -s src/HotelReservation.BackOffice -o Migrations
```

Les tables sont en `utf8mb4` ; la comparaison de texte de MySQL ignore les majuscules et les accents (`utf8mb4_0900_ai_ci`).

Règles en base (contraintes CHECK, appliquées par MySQL 8.0.16 et plus) : e-mails uniques (utilisateurs, clients), numéro de chambre unique, `DateFin > DateDebut`, montant de paiement > 0, prix ≥ 0, capacité > 0. Supprimer une réservation supprime ses paiements ; un type de chambre, une chambre ou un client ayant des réservations ne peut pas être supprimé.

## Couche métier (HotelReservation.Services)

Les deux applications web enregistrent la couche métier avec `builder.Services.AddHotelServices(builder.Configuration);` puis reçoivent les services par injection de dépendances (ex. `IReservationService` dans un contrôleur).

| Service | Rôle |
|---|---|
| `IReservationService` | Créer, modifier, confirmer, annuler, clôturer une réservation ; vérifier le chevauchement ; calculer le prix total |
| `IChambreService` | Gérer les chambres, les mettre hors service, vérifier la disponibilité, rechercher / filtrer / trier les chambres libres |
| `ITypeChambreService` | Gérer les types de chambres (prix par nuit, capacité) |
| `IClientService` | Créer un compte, se connecter, modifier le profil et le mot de passe, consulter ses réservations |
| `IUtilisateurService` | Comptes du personnel (administrateur, employé), connexion, rôles |
| `IPaiementService` | Enregistrer / valider un paiement, calculer le solde restant |
| `IAlerteService` | Alertes du back office (nouvelle réservation, paiement reçu ou échoué, annulation, e-mail non envoyé) |
| `IEmailService` | Envoi des e-mails avec MailKit |
| `ITableauDeBordService` | Occupation, arrivées et départs du jour, séjours en cours, encaissements du mois |
| `IQrCodeService` | Image PNG du QR code d'une réservation (QRCoder) |
| `IDocumentPdfService` | Reçu de paiement et bon de réservation avec QR code (QuestPDF) |
| `IExportExcelService` | Exports Excel des réservations, clients et paiements (ClosedXML) |

Règles métier appliquées :

- **Chevauchement** : une chambre ne peut pas avoir deux réservations actives (non annulées) sur des nuits communes. Un client peut arriver le jour où le précédent part. La vérification et l'enregistrement se font dans une transaction sérialisable pour éviter deux réservations simultanées.
- **Dates** : départ après l'arrivée, arrivée pas dans le passé. Seule la date compte (pas l'heure).
- **Prix total** = prix par nuit du type de chambre × nombre de nuits.
- **Statuts** : une réservation est créée « EnAttente », passe « Confirmee » quand elle est entièrement payée ou validée manuellement par un employé (QR code généré + e-mail de confirmation), puis « Terminee » au départ. L'annulation rembourse les paiements réussis. En ligne, un client ne peut annuler que ses propres réservations, et avant le jour d'arrivée.
- **Paiements** : montant > 0 et jamais supérieur au reste à payer. Un paiement échoué crée une alerte.
- **Comptes** : e-mail unique (sans tenir compte des majuscules), mot de passe d'au moins 8 caractères avec une lettre et un chiffre, haché avec BCrypt. Il reste toujours au moins un administrateur.
- **Suppressions** : un type utilisé par des chambres, une chambre ou un client ayant des réservations ne peuvent pas être supprimés.

Une règle non respectée lève une `RegleMetierException` dont le message, en français, peut être affiché tel quel à l'utilisateur ; un élément inexistant lève une `EntiteIntrouvableException`.

### Configuration des e-mails

Section `Email` de `appsettings.json`. Par défaut `"Actif": false` : les e-mails ne sont pas envoyés, seulement écrits dans les logs. Pour les activer, renseignez le serveur SMTP et l'expéditeur, et gardez le mot de passe hors du dépôt avec les secrets utilisateur :

```bash
dotnet user-secrets init --project src/HotelReservation.WebClient
dotnet user-secrets set "Email:Actif" "true" --project src/HotelReservation.WebClient
dotnet user-secrets set "Email:NomUtilisateur" "votre.adresse@gmail.com" --project src/HotelReservation.WebClient
dotnet user-secrets set "Email:MotDePasse" "mot-de-passe-d-application" --project src/HotelReservation.WebClient
dotnet user-secrets set "Email:ExpediteurEmail" "votre.adresse@gmail.com" --project src/HotelReservation.WebClient
```

Si l'envoi échoue, la réservation reste valide et une alerte « EchecEmail » apparaît dans le back office.

## Back-office de bureau (HotelReservation.BackOffice.Wpf)

Application **WPF** (Windows, .NET 10) réservée au personnel, entièrement en français, construite selon le modèle **MVVM**
avec CommunityToolkit.Mvvm. Elle réutilise **tels quels** les projets `Data` et `Services` et la même base MySQL que le
site client : une réservation faite sur le site apparaît dans le back-office (le compteur d'alertes se met à jour chaque minute).

Lancement : dans Visual Studio, clic droit sur `HotelReservation.BackOffice.Wpf` → « Définir comme projet de démarrage »
puis F5 (le profil de `Properties/launchSettings.json` met `DOTNET_ENVIRONMENT=Development`, donc les données de
démonstration sont créées dans une base vide). En ligne de commande : `dotnet run --project src/HotelReservation.BackOffice.Wpf`.
La chaîne de connexion MySQL se règle dans `src/HotelReservation.BackOffice.Wpf/appsettings.json` (comme pour les projets web).

| Écran | Fonctions |
|---|---|
| Connexion | E-mail + mot de passe (BCrypt), blocage 15 min après 5 échecs, rôles Administrateur / Réceptionniste |
| Tableau de bord | Réservations en attente, arrivées et départs du jour, encaissé du mois, chambres ce soir, graphique d'occupation sur 14 nuits, dernières alertes |
| Réservations | Recherche (n°, client, e-mail, chambre), filtres statut et période, tri par colonne, pagination, export Excel |
| Fiche réservation | Séjour, QR code, paiements ; modifier, confirmer, annuler, arrivée (check-in), départ (check-out), encaisser, valider un virement, bon de réservation et reçus PDF |
| Nouvelle réservation | Client (ou nouveau client), dates, personnes, type, tri ; liste paginée des chambres libres avec prix du séjour |
| Réception | Champ prêt pour un lecteur de QR code (ou n° de réservation), arrivées et départs du jour |
| Clients | Recherche, filtre, tri, pagination, création au guichet (mot de passe provisoire), fiche et historique, export Excel |
| Paiements | Filtres statut, mode, période et texte ; total encaissé ; valider / échec ; reçu PDF ; export Excel |
| Chambres, types de chambres | Filtres (type, état, libres/occupées ce soir), mise hors service ; création, modification, suppression (administrateur) |
| Personnel | Comptes du personnel, rôle, réinitialisation du mot de passe (administrateur) |
| Alertes | Filtre par type, non lues, recherche, tri, pagination ; marquer comme lue |

Organisation du code :

- `Views/` : fenêtres et écrans XAML (une vue par écran, aucun traitement dans le code-behind) ;
- `ViewModels/` : un ViewModel par écran (`PageBase`) ou formulaire modal (`FormulaireBase`, validation DataAnnotations) ;
- `Infrastructure/` : navigation entre écrans, session de l'employé connecté, accès aux Services (`Metier` : un `DbContext`
  par opération), liste paginée et triable (`ListePaginee<T>`), convertisseurs, boîtes de dialogue ;
- `Themes/Styles.xaml` : couleurs et styles (mêmes couleurs que la version web).

**Fichiers logs** : l'application écrit un fichier par jour dans `logs/backoffice-AAAAMMJJ.log`, à côté de l'exécutable
(`bin/Debug/net10.0-windows/logs/`) : connexions et échecs de connexion, créations, annulations, paiements, suppressions,
exports et erreurs. Le menu « Fichiers logs » (en bas à gauche) ouvre ce dossier.

Les fonctions et les règles sont les mêmes que dans la version web décrite ci-dessous (rôles, arrivée et départ).

## Back office web (HotelReservation.BackOffice)

Première version du back-office, en ASP.NET Core MVC, conservée dans la solution. Elle est réservée au personnel et entièrement en français.

### Premier démarrage

Au démarrage, le back office applique les migrations puis, si la base ne contient aucun utilisateur, crée l'administrateur défini dans la section `Initialisation` de `appsettings.json` :

| Compte | E-mail | Mot de passe | Rôle |
|---|---|---|---|
| Administrateur | `admin@hotel.local` | `Admin12345` | Administrateur |
| Réceptionniste (données de démo) | `reception@hotel.local` | `Reception123` | Réceptionniste |

**Changez le mot de passe de l'administrateur après la première connexion** (menu en haut à droite → « Changer mon mot de passe »).

En développement (`appsettings.Development.json`, `"DonneesDemo": true`), une base vide est remplie avec des données d'exemple : 4 types de chambres, 10 chambres, une réceptionniste, 3 clients (mot de passe `Client1234`) et quelques réservations autour de la date du jour.

Les coordonnées de l'hôtel imprimées sur les reçus et bons PDF se règlent dans la section `Hotel`.

### Rôles

| Fonction | Réceptionniste | Administrateur |
|---|:---:|:---:|
| Tableau de bord, alertes | ✔ | ✔ |
| Réservations : recherche, création au guichet, modification, confirmation, annulation | ✔ | ✔ |
| Réception : retrouver une réservation par QR code ou numéro, arrivée (check-in), départ (check-out) | ✔ | ✔ |
| Paiements : encaisser, valider un virement, marquer un échec, reçu PDF | ✔ | ✔ |
| Clients : créer, modifier, consulter l'historique | ✔ | ✔ |
| Chambres : consulter, mettre hors service / en service | ✔ | ✔ |
| Exports Excel (réservations, clients, paiements) | ✔ | ✔ |
| Types de chambres et chambres : créer, modifier, supprimer | | ✔ |
| Supprimer un client sans réservation | | ✔ |
| Comptes du personnel : créer, changer le rôle, réinitialiser le mot de passe, supprimer | | ✔ |

### Sécurité

- Connexion par cookie (`HttpOnly`, `SameSite=Strict`, 8 h glissantes) ; mots de passe hachés avec BCrypt.
- Toutes les pages demandent d'être connecté ; les pages d'administration exigent le rôle Administrateur.
- Le compte est revérifié à chaque requête : un compte supprimé est déconnecté et un changement de rôle s'applique immédiatement.
- Tous les formulaires sont protégés contre le CSRF (jeton anti-falsification).
- Les montants acceptent la virgule ou le point (« 62,50 » ou « 62.50 »).

### Arrivée et départ

- **Arrivée (check-in)** : possible pour une réservation confirmée dont le séjour couvre aujourd'hui. Elle est tracée par une alerte « Arrivée » et associe l'employé à la réservation. La page « Réception » permet de retrouver la réservation en scannant le QR code du bon (un lecteur USB saisit le texte du code) ou en tapant son numéro.
- **Départ (check-out)** : clôture le séjour (statut « Terminée ») si le solde est réglé.

Le diagramme de classes ne prévoit pas de champ « arrivé » sur la réservation : l'arrivée n'est donc pas un statut, seulement une trace dans les alertes.

## Site client (HotelReservation.WebClient)

Le site public où les clients réservent : `dotnet run --project src/HotelReservation.WebClient`, puis
http://localhost:5002. Il utilise la même base MySQL et la même couche métier que le back office : une réservation
faite sur le site apparaît tout de suite dans le back office (avec une alerte « Nouvelle réservation »).

| Page | Rôle |
|---|---|
| Accueil | Formulaire de recherche (dates, voyageurs) et présentation des types de chambres |
| Nos chambres | Catalogue des types de chambres (prix par nuit, capacité, description, photo si `ImageUrl` est renseignée) |
| Disponibilités | Types de chambres libres sur la période, filtres (type, prix max) et tri, prix total du séjour |
| Réserver | Récapitulatif puis création de la réservation « En attente » ; le numéro de chambre est attribué automatiquement |
| Règlement | Carte bancaire (paiement **simulé**) : la réservation est confirmée, QR code et e-mail ; ou règlement à l'arrivée |
| Mes réservations | Réservations à venir et historique, détail, QR code, bon de réservation PDF, reçus PDF, annulation |
| Compte | Création de compte, connexion, profil, changement de mot de passe |

- On peut consulter les chambres et les disponibilités sans compte ; réserver demande de se connecter
  (ou de créer un compte), puis ramène au récapitulatif.
- **Paiement simulé** : projet pédagogique, aucun prestataire de paiement. Le numéro de carte est contrôlé
  (clé de Luhn, date d'expiration, cryptogramme) puis oublié : il n'est ni enregistré, ni journalisé, ni réaffiché.
  Carte de test : `4242 4242 4242 4242`, n'importe quelle date future, cryptogramme `123`.
- **Annulation** en ligne jusqu'à la veille de l'arrivée ; les paiements sont passés en « Remboursé ».
- Un client ne voit que ses propres réservations (celle d'un autre client répond « introuvable »).
- Si deux clients réservent la dernière chambre d'un type en même temps, le second reçoit la chambre suivante libre
  du même type, ou un message s'il n'y en a plus.
- Au démarrage, le site crée la base ou applique les migrations manquantes (comme le back office), pour pouvoir être
  lancé en premier. Mettez `"Initialisation": { "AppliquerMigrations": false }` dans son `appsettings.json` pour l'empêcher.
  Les comptes du personnel et les données de démonstration restent créés par le back office.
- Comptes clients de démonstration (créés par le back office en développement) : `yassine.aitelgazzar@exemple.fr`,
  `mohamed.youssouf@exemple.fr`, `bader.choukri@exemple.fr`, `abderrahman.zahir@exemple.fr`, mot de passe `Client1234`.

## Tests

```bash
dotnet test
```

Les tests utilisent une base SQLite en mémoire recréée pour chaque test et une horloge figée.
Les tests du site client démarrent le vrai site en mémoire (`WebApplicationFactory`) sur SQLite à la place de MySQL,
et parcourent les pages comme un navigateur : recherche, inscription, réservation, paiement, annulation, accès interdit
à la réservation d'un autre client.

## Avancement

- [x] 1. Initialiser le dépôt GitHub et la solution .NET (Data / Services / BackOffice / WebClient)
- [x] 2. Modéliser les entités EF Core et générer la première migration + base de données
- [x] 3. Couche métier (Services) : réservations, chambres, clients, utilisateurs, paiements, alertes, e-mails + tests unitaires
- [x] 4. Back office (MVC) : connexion et rôles, chambres et types, réservations (arrivée / départ), clients, paiements (reçu PDF), alertes, personnel, tableau de bord, exports Excel
- [x] 5. Site client (MVC) : catalogue, recherche de disponibilités, compte client, réservation, paiement en ligne simulé, QR code et bon PDF, annulation + tests d'intégration
- [x] 6. Back-office de bureau en WPF (MVVM), comme demandé par le cahier des charges : toutes les fonctions du back office, recherche, filtrage, tri et pagination, exports PDF/Excel, fichiers logs
