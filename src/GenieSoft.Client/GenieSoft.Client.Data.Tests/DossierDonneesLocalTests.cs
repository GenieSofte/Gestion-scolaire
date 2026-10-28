using GenieSoft.Client.Data;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Tour de sécurité avant l'installateur (2026-10-28) : la case « Lancer GénieSoft » d'un installateur lance le programme en
/// administrateur, qui peut écrire dans Program Files. La base n'y est jamais créée : elle serait lisible par tous les comptes du PC, puis
/// plus inscriptible au lancement normal.</summary>
public sealed class DossierDonneesLocalTests : IDisposable
{
    private readonly string _programme = Directory.CreateTempSubdirectory("geniesoft-programme-").FullName;
    private readonly string _utilisateur = Path.Combine(Path.GetTempPath(), $"geniesoft-utilisateur-{Guid.NewGuid():N}");

    public void Dispose()
    {
        Directory.Delete(_programme, recursive: true);
        if (Directory.Exists(_utilisateur)) Directory.Delete(_utilisateur, recursive: true);
    }

    [Fact]
    public void Un_nouveau_poste_range_ses_donnees_dans_le_dossier_de_l_utilisateur_meme_si_le_programme_est_inscriptible()
    {
        var dossier = DossierDonneesLocal.Choisir(_programme, _utilisateur);

        Assert.Equal(_utilisateur, dossier);
        Assert.True(Directory.Exists(_utilisateur));
    }

    [Fact]
    public void Un_poste_dont_la_base_est_deja_a_cote_du_programme_la_garde()
    {
        File.WriteAllText(Path.Combine(_programme, "geniesoft-local.db"), "");

        Assert.Equal(_programme, DossierDonneesLocal.Choisir(_programme, _utilisateur));
        Assert.False(Directory.Exists(_utilisateur));
    }
}
