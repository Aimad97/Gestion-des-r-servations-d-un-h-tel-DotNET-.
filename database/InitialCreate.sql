IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE TABLE [Alertes] (
        [Id] int NOT NULL IDENTITY,
        [Type] nvarchar(50) NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [Date] datetime2 NOT NULL,
        [EstLue] bit NOT NULL,
        CONSTRAINT [PK_Alertes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE TABLE [Clients] (
        [Id] int NOT NULL IDENTITY,
        [Nom] nvarchar(100) NOT NULL,
        [Prenom] nvarchar(100) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Telephone] nvarchar(20) NULL,
        [MotDePasseHash] nvarchar(256) NOT NULL,
        [DateInscription] datetime2 NOT NULL,
        CONSTRAINT [PK_Clients] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE TABLE [TypesChambre] (
        [Id] int NOT NULL IDENTITY,
        [Nom] nvarchar(100) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [PrixParNuit] decimal(18,2) NOT NULL,
        [Capacite] int NOT NULL,
        [ImageUrl] nvarchar(500) NULL,
        CONSTRAINT [PK_TypesChambre] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TypeChambre_Capacite] CHECK ([Capacite] > 0),
        CONSTRAINT [CK_TypeChambre_PrixParNuit] CHECK ([PrixParNuit] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE TABLE [Utilisateurs] (
        [Id] int NOT NULL IDENTITY,
        [Nom] nvarchar(100) NOT NULL,
        [Prenom] nvarchar(100) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [MotDePasseHash] nvarchar(256) NOT NULL,
        [Role] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_Utilisateurs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE TABLE [Chambres] (
        [Id] int NOT NULL IDENTITY,
        [Numero] nvarchar(10) NOT NULL,
        [Etage] int NOT NULL,
        [TypeChambreId] int NOT NULL,
        [EstDisponible] bit NOT NULL,
        CONSTRAINT [PK_Chambres] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Chambres_TypesChambre_TypeChambreId] FOREIGN KEY ([TypeChambreId]) REFERENCES [TypesChambre] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE TABLE [Reservations] (
        [Id] int NOT NULL IDENTITY,
        [ClientId] int NOT NULL,
        [ChambreId] int NOT NULL,
        [EmployeId] int NULL,
        [DateDebut] datetime2 NOT NULL,
        [DateFin] datetime2 NOT NULL,
        [DateCreation] datetime2 NOT NULL,
        [Statut] nvarchar(30) NOT NULL,
        [QrCodeData] nvarchar(500) NULL,
        CONSTRAINT [PK_Reservations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Reservation_Dates] CHECK ([DateFin] > [DateDebut]),
        CONSTRAINT [FK_Reservations_Chambres_ChambreId] FOREIGN KEY ([ChambreId]) REFERENCES [Chambres] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reservations_Clients_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [Clients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reservations_Utilisateurs_EmployeId] FOREIGN KEY ([EmployeId]) REFERENCES [Utilisateurs] ([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE TABLE [Paiements] (
        [Id] int NOT NULL IDENTITY,
        [ReservationId] int NOT NULL,
        [Montant] decimal(18,2) NOT NULL,
        [DatePaiement] datetime2 NOT NULL,
        [ModePaiement] nvarchar(30) NOT NULL,
        [Statut] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_Paiements] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Paiement_Montant] CHECK ([Montant] > 0),
        CONSTRAINT [FK_Paiements_Reservations_ReservationId] FOREIGN KEY ([ReservationId]) REFERENCES [Reservations] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Alertes_EstLue_Date] ON [Alertes] ([EstLue], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Chambres_Numero] ON [Chambres] ([Numero]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Chambres_TypeChambreId] ON [Chambres] ([TypeChambreId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Clients_Email] ON [Clients] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Paiements_ReservationId] ON [Paiements] ([ReservationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reservations_ChambreId_DateDebut_DateFin] ON [Reservations] ([ChambreId], [DateDebut], [DateFin]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reservations_ClientId] ON [Reservations] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reservations_EmployeId] ON [Reservations] ([EmployeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TypesChambre_Nom] ON [TypesChambre] ([Nom]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Utilisateurs_Email] ON [Utilisateurs] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205151648_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205151648_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

