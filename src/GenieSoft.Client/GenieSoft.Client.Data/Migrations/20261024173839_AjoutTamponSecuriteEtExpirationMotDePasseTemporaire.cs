using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutTamponSecuriteEtExpirationMotDePasseTemporaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "mot_de_passe_temporaire_expire_le",
                table: "utilisateur",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "tampon_securite",
                table: "utilisateur",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Même reprise que côté serveur pour les mots de passe temporaires déjà distribués (vérifiés aussi à la connexion hors-ligne).
            migrationBuilder.Sql("UPDATE utilisateur SET mot_de_passe_temporaire_expire_le = strftime('%Y-%m-%d %H:%M:%S', 'now', '+72 hours') WHERE doit_changer_mot_de_passe = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "mot_de_passe_temporaire_expire_le",
                table: "utilisateur");

            migrationBuilder.DropColumn(
                name: "tampon_securite",
                table: "utilisateur");
        }
    }
}
