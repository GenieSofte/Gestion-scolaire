using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Entities;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

/// <summary>Travail 10c/10d : deux écoles sur la même base. Par EF (filtre global) ET par SQL brut (RLS), l'école A ne voit ni ne
/// modifie rien de l'école B ; les lignes système restent communes. La RLS est vérifiée avec un rôle ORDINAIRE, comme l'API en
/// production : le rôle des conteneurs de test est super-utilisateur et l'ignorerait.</summary>
[Collection("PostgreSql")]
public sealed class IsolementEcolesTests(PostgreSqlFixture fixture) : IAsyncLifetime
{
    // Deux écoles neuves par test : les tests partagent la base de la collection.
    private readonly Guid EcoleA = Guid.NewGuid();
    private readonly Guid EcoleB = Guid.NewGuid();
    private const string Role = "api_essai_rls";
    private string _chaineRoleOrdinaire = string.Empty;

    private sealed class Utilisateur(Guid? ecole) : ICurrentUserService
    {
        public Guid? UtilisateurId => null;
        public Guid? EtablissementId => ecole;
        public IReadOnlyList<string> Permissions => [];
    }

    public async Task InitializeAsync()
    {
        await using var admin = fixture.CreerContexte();
        await admin.Database.OpenConnectionAsync();
        await admin.Database.ExecuteSqlRawAsync(SecuriteNiveauLigne.ScriptActivation);
        await admin.Database.ExecuteSqlRawAsync($"""
            DO $$ BEGIN
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = '{Role}') THEN CREATE ROLE {Role} LOGIN PASSWORD 'essai'; END IF;
            END $$;
            GRANT USAGE ON SCHEMA public TO {Role};
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO {Role};
            """);
        // Les écoles n'existent pas dans cette base d'essai : on suspend les clés étrangères le temps de poser les motifs.
        await admin.Database.ExecuteSqlRawAsync("SET session_replication_role = replica");
        admin.AddRange(new MotifAbsence("A-" + EcoleA.ToString()[..6], "Motif de A", false, EcoleA),
            new MotifAbsence("B-" + EcoleB.ToString()[..6], "Motif de B", false, EcoleB),
            new MotifAbsence("S-" + EcoleA.ToString()[..6], "Motif système", true, null));
        await admin.SaveChangesAsync();
        await admin.Database.ExecuteSqlRawAsync("SET session_replication_role = DEFAULT");

        _chaineRoleOrdinaire = new NpgsqlConnectionStringBuilder(fixture.ChaineConnexion) { Username = Role, Password = "essai" }.ConnectionString;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private GenieSoftDbContext Contexte(Guid? ecole, string? chaine = null) =>
        new(new DbContextOptionsBuilder<GenieSoftDbContext>().UseNpgsql(chaine ?? fixture.ChaineConnexion)
            .AddInterceptors(new EcoleCouranteConnexionInterceptor()).Options, new Utilisateur(ecole));

    private Task<List<string>> MotifsEssaiAsync(GenieSoftDbContext c, bool sansFiltre = false) =>
        (sansFiltre ? c.MotifsAbsence.IgnoreQueryFilters() : c.MotifsAbsence)
            .Where(m => m.EtablissementId == EcoleA || m.EtablissementId == EcoleB || (m.EtablissementId == null && m.Code == "S-" + EcoleA.ToString().Substring(0, 6)))
            .Select(m => m.Libelle).OrderBy(l => l).ToListAsync();

    [Fact]
    public async Task Le_filtre_EF_ne_montre_que_l_ecole_du_jeton_et_les_lignes_systeme()
    {
        await using var c = Contexte(EcoleA);
        Assert.Equal(["Motif de A", "Motif système"], await MotifsEssaiAsync(c));
    }

    [Fact]
    public async Task La_base_refuse_l_autre_ecole_meme_en_SQL_brut_et_sans_filtre_EF()
    {
        await using var c = Contexte(EcoleA, _chaineRoleOrdinaire);

        // IgnoreQueryFilters : le premier verrou est retiré exprès, la RLS doit tenir seule.
        Assert.Equal(["Motif de A", "Motif système"], await MotifsEssaiAsync(c, sansFiltre: true));
        var modifiees = await c.Database.ExecuteSqlInterpolatedAsync($"UPDATE motif_absence SET libelle = 'piraté' WHERE etablissement_id = {EcoleB}");
        Assert.Equal(0, modifiees);
    }

    [Fact]
    public async Task La_base_refuse_d_ecrire_une_ligne_pour_une_autre_ecole()
    {
        await using var c = Contexte(EcoleA, _chaineRoleOrdinaire);
        c.MotifsAbsence.Add(new MotifAbsence("X-" + Guid.NewGuid().ToString()[..6], "Intrus", false, EcoleB));

        var erreur = await Assert.ThrowsAsync<DbUpdateException>(() => c.SaveChangesAsync());
        Assert.Contains("row-level security", erreur.InnerException?.Message ?? string.Empty);
    }

    [Fact]
    public async Task Sans_ecole_tache_de_fond_ou_porte_anonyme_rien_n_est_restreint()
    {
        await using var c = Contexte(null, _chaineRoleOrdinaire);
        Assert.Equal(["Motif de A", "Motif de B", "Motif système"], await MotifsEssaiAsync(c));
    }

    [Fact]
    public async Task Toute_table_qui_porte_une_ecole_est_protegee()
    {
        await using var c = fixture.CreerContexte();
        var nonProtegees = await c.Database.SqlQueryRaw<string>("""
            SELECT cl.relname AS "Value" FROM information_schema.columns col
            JOIN pg_class cl ON cl.relname = col.table_name AND cl.relkind = 'r'
            JOIN pg_namespace n ON n.oid = cl.relnamespace AND n.nspname = col.table_schema
            WHERE col.table_schema = current_schema() AND col.column_name = 'etablissement_id'
              AND NOT (cl.relrowsecurity AND cl.relforcerowsecurity
                       AND EXISTS (SELECT 1 FROM pg_policies p WHERE p.tablename = cl.relname AND p.policyname = 'isolement_ecole'))
            """).ToListAsync();

        Assert.Empty(nonProtegees);
    }
}
