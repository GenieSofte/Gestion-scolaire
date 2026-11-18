using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class StockageCurseurTests : IDisposable
{
    private readonly List<string> _fichiers = new();
    private readonly List<GenieSoftLocalDbContext> _contextes = new();

    public void Dispose()
    {
        foreach (var c in _contextes) c.Dispose();
        SqliteConnection.ClearAllPools();
        foreach (var f in _fichiers)
        {
            foreach (var suffixe in new[] { "", "-wal", "-shm", "-journal" })
            {
                if (File.Exists(f + suffixe)) File.Delete(f + suffixe);
            }
        }
    }

    private GenieSoftLocalDbContext CreerBase()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-curseur-{Guid.NewGuid()}.db");
        _fichiers.Add(chemin);
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        MigrationsLocales.Appliquer(contexte);
        _contextes.Add(contexte);
        return contexte;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Droits_elargis_apres_un_tirage_restreint_font_repartir_le_curseur_de_zero()
    {
        var contexte = CreerBase();
        string[] admin = ["eleve.consulter", "paiement.consulter"], comptable = ["paiement.consulter"];
        Assert.Equal(0, await StockageCurseur.AjusterAuxDroitsAsync(contexte, admin, Ct));
        await StockageCurseur.EcrireAsync(contexte, 100, Ct);

        Assert.Equal(100, await StockageCurseur.AjusterAuxDroitsAsync(contexte, comptable, Ct)); // moins de droits : on continue
        await StockageCurseur.EcrireAsync(contexte, 200, Ct);

        // Redevenu administrateur : les élèves sautés entre 100 et 200 doivent être re-tirés.
        Assert.Equal(0, await StockageCurseur.AjusterAuxDroitsAsync(contexte, admin, Ct));
        Assert.Equal(0, await StockageCurseur.LireAsync(contexte, Ct));
        await StockageCurseur.EcrireAsync(contexte, 300, Ct);
        Assert.Equal(300, await StockageCurseur.AjusterAuxDroitsAsync(contexte, admin, Ct)); // mêmes droits : pas de re-tirage
    }

    [Fact]
    public async Task Poste_synchronise_avant_le_suivi_des_droits_re_tire_une_fois()
    {
        var contexte = CreerBase();
        await StockageCurseur.EcrireAsync(contexte, 50, Ct);
        Assert.Equal(0, await StockageCurseur.AjusterAuxDroitsAsync(contexte, ["eleve.consulter"], Ct));
        await StockageCurseur.EcrireAsync(contexte, 60, Ct);
        Assert.Equal(60, await StockageCurseur.AjusterAuxDroitsAsync(contexte, ["eleve.consulter"], Ct));
    }

    [Fact]
    public async Task Base_vide_se_lit_comme_zero()
    {
        var contexte = CreerBase();
        Assert.Equal(0, await StockageCurseur.LireAsync(contexte, Ct));
    }

    [Theory]
    [InlineData(42L)]
    [InlineData(5_000_000_000L)]
    public async Task Ecrire_puis_lire_donne_la_meme_valeur(long valeur)
    {
        var contexte = CreerBase();
        await StockageCurseur.EcrireAsync(contexte, valeur, Ct);

        Assert.Equal(valeur, await StockageCurseur.LireAsync(contexte, Ct));
    }

    [Fact]
    public async Task Ecrire_deux_fois_met_a_jour_une_seule_ligne()
    {
        var contexte = CreerBase();
        await StockageCurseur.EcrireAsync(contexte, 10, Ct);
        await StockageCurseur.EcrireAsync(contexte, 20, Ct);

        Assert.Equal(20, await StockageCurseur.LireAsync(contexte, Ct));
        Assert.Equal(1, await contexte.ParametresLocaux.CountAsync(p => p.Cle == "curseur_synchronisation", Ct));
    }

    [Fact]
    public async Task Une_valeur_corrompue_se_lit_comme_zero()
    {
        var contexte = CreerBase();
        contexte.ParametresLocaux.Add(new ParametreLocal("curseur_synchronisation", "pas-un-nombre"));
        await contexte.SaveChangesAsync(Ct);

        Assert.Equal(0, await StockageCurseur.LireAsync(contexte, Ct));
    }

    [Fact]
    public async Task Ecrire_apres_une_valeur_corrompue_la_remplace()
    {
        var contexte = CreerBase();
        contexte.ParametresLocaux.Add(new ParametreLocal("curseur_synchronisation", "xyz"));
        await contexte.SaveChangesAsync(Ct);

        await StockageCurseur.EcrireAsync(contexte, 7, Ct);

        Assert.Equal(7, await StockageCurseur.LireAsync(contexte, Ct));
    }

    [Fact]
    public async Task Le_curseur_ne_recule_jamais()
    {
        var contexte = CreerBase();
        await StockageCurseur.EcrireAsync(contexte, 100, Ct);
        await StockageCurseur.EcrireAsync(contexte, 50, Ct);

        Assert.Equal(100, await StockageCurseur.LireAsync(contexte, Ct));
    }
}
