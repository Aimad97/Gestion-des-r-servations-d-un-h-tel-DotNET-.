-- Script de création de la base MySQL 8.0 (généré par « dotnet ef migrations script »).
-- À exécuter dans MySQL Workbench (File > Open SQL Script, puis l'éclair « Execute »)
-- ou en ligne de commande : mysql -u root -p < database/InitialCreate.sql

CREATE DATABASE IF NOT EXISTS `hotel_reservation` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
USE `hotel_reservation`;

CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) NOT NULL,
    `ProductVersion` varchar(32) NOT NULL,
    PRIMARY KEY (`MigrationId`)
);

START TRANSACTION;
CREATE TABLE `Alertes` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Type` varchar(50) NOT NULL,
    `Message` varchar(500) NOT NULL,
    `Date` datetime(6) NOT NULL,
    `EstLue` tinyint(1) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `Clients` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nom` varchar(100) NOT NULL,
    `Prenom` varchar(100) NOT NULL,
    `Email` varchar(256) NOT NULL,
    `Telephone` varchar(20) NULL,
    `MotDePasseHash` varchar(256) NOT NULL,
    `DateInscription` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `TypesChambre` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nom` varchar(100) NOT NULL,
    `Description` varchar(1000) NULL,
    `PrixParNuit` decimal(18,2) NOT NULL,
    `Capacite` int NOT NULL,
    `ImageUrl` varchar(500) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_TypeChambre_Capacite` CHECK (Capacite > 0),
    CONSTRAINT `CK_TypeChambre_PrixParNuit` CHECK (PrixParNuit >= 0)
);

CREATE TABLE `Utilisateurs` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nom` varchar(100) NOT NULL,
    `Prenom` varchar(100) NOT NULL,
    `Email` varchar(256) NOT NULL,
    `MotDePasseHash` varchar(256) NOT NULL,
    `Role` varchar(30) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `Chambres` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Numero` varchar(10) NOT NULL,
    `Etage` int NOT NULL,
    `TypeChambreId` int NOT NULL,
    `EstDisponible` tinyint(1) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Chambres_TypesChambre_TypeChambreId` FOREIGN KEY (`TypeChambreId`) REFERENCES `TypesChambre` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `Reservations` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `ClientId` int NOT NULL,
    `ChambreId` int NOT NULL,
    `EmployeId` int NULL,
    `DateDebut` datetime(6) NOT NULL,
    `DateFin` datetime(6) NOT NULL,
    `DateCreation` datetime(6) NOT NULL,
    `Statut` varchar(30) NOT NULL,
    `QrCodeData` varchar(500) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_Reservation_Dates` CHECK (DateFin > DateDebut),
    CONSTRAINT `FK_Reservations_Chambres_ChambreId` FOREIGN KEY (`ChambreId`) REFERENCES `Chambres` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Reservations_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `Clients` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Reservations_Utilisateurs_EmployeId` FOREIGN KEY (`EmployeId`) REFERENCES `Utilisateurs` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `Paiements` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `ReservationId` int NOT NULL,
    `Montant` decimal(18,2) NOT NULL,
    `DatePaiement` datetime(6) NOT NULL,
    `ModePaiement` varchar(30) NOT NULL,
    `Statut` varchar(30) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_Paiement_Montant` CHECK (Montant > 0),
    CONSTRAINT `FK_Paiements_Reservations_ReservationId` FOREIGN KEY (`ReservationId`) REFERENCES `Reservations` (`Id`) ON DELETE CASCADE
);

CREATE INDEX `IX_Alertes_EstLue_Date` ON `Alertes` (`EstLue`, `Date`);

CREATE UNIQUE INDEX `IX_Chambres_Numero` ON `Chambres` (`Numero`);

CREATE INDEX `IX_Chambres_TypeChambreId` ON `Chambres` (`TypeChambreId`);

CREATE UNIQUE INDEX `IX_Clients_Email` ON `Clients` (`Email`);

CREATE INDEX `IX_Paiements_ReservationId` ON `Paiements` (`ReservationId`);

CREATE INDEX `IX_Reservations_ChambreId_DateDebut_DateFin` ON `Reservations` (`ChambreId`, `DateDebut`, `DateFin`);

CREATE INDEX `IX_Reservations_ClientId` ON `Reservations` (`ClientId`);

CREATE INDEX `IX_Reservations_EmployeId` ON `Reservations` (`EmployeId`);

CREATE UNIQUE INDEX `IX_TypesChambre_Nom` ON `TypesChambre` (`Nom`);

CREATE UNIQUE INDEX `IX_Utilisateurs_Email` ON `Utilisateurs` (`Email`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261210214928_InitialCreate', '10.0.15');

CREATE USER 'hotel'@'localhost' IDENTIFIED BY 'Hotel123!';
GRANT ALL PRIVILEGES ON hotel_reservation.* TO 'hotel'@'localhost';

COMMIT;

