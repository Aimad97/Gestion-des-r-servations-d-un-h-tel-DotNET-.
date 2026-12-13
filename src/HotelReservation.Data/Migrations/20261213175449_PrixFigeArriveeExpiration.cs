using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelReservation.Data.Migrations
{
    /// <inheritdoc />
    public partial class PrixFigeArriveeExpiration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DateArrivee",
                table: "Reservations",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpireLe",
                table: "Reservations",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrixParNuit",
                table: "Reservations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Réservations déjà en base : elles gardent le tarif actuel de leur type de chambre.
            migrationBuilder.Sql("""
                UPDATE `Reservations` r
                JOIN `Chambres` c ON c.`Id` = r.`ChambreId`
                JOIN `TypesChambre` t ON t.`Id` = c.`TypeChambreId`
                SET r.`PrixParNuit` = t.`PrixParNuit`;
                """);

            // Les montants sont maintenant affichés en dirhams : même symbole dans les anciennes alertes.
            migrationBuilder.Sql("UPDATE `Alertes` SET `Message` = REPLACE(`Message`, '€', 'DH');");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reservation_PrixParNuit",
                table: "Reservations",
                sql: "PrixParNuit >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Reservation_PrixParNuit",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "DateArrivee",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "ExpireLe",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "PrixParNuit",
                table: "Reservations");
        }
    }
}
