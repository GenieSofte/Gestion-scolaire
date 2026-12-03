using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IsolementEcolesRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Travail 10d : RLS par école sur toutes les tables qui portent etablissement_id (voir SecuriteNiveauLigne).
            migrationBuilder.Sql(SecuriteNiveauLigne.ScriptActivation);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SecuriteNiveauLigne.ScriptDesactivation);
        }
    }
}
