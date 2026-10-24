using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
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
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "tampon_securite",
                table: "utilisateur",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Comptes existants : un tampon propre à chacun, et une échéance pour les mots de passe temporaires déjà distribués
            // (sans quoi ils resteraient valables indéfiniment).
            migrationBuilder.Sql("UPDATE utilisateur SET tampon_securite = gen_random_uuid();");
            migrationBuilder.Sql("UPDATE utilisateur SET mot_de_passe_temporaire_expire_le = now() + interval '72 hours' WHERE doit_changer_mot_de_passe;");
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
