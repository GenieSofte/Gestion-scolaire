using GenieSoft.Client.Data;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Tour de sécurité avant l'installateur (2026-10-28) : Data Protection écrivait les clés du trousseau en clair à côté de la base,
/// si bien qu'une copie du dossier de données suffisait à la déchiffrer. Sous Windows, le trousseau est désormais scellé au compte
/// Windows ; la clé d'un poste existant y passe sans perte, et l'ancien trousseau disparaît.</summary>
public sealed class TrousseauClesPosteTests : IDisposable
{
    private static readonly TrousseauClesPoste TrousseauScelle = new("-scelle", _ => { });

    private readonly string _dossier = Directory.CreateTempSubdirectory("geniesoft-trousseau-").FullName;

    public void Dispose() => Directory.Delete(_dossier, recursive: true);

    [Fact]
    public void La_cle_d_un_poste_existant_passe_dans_le_trousseau_scelle_et_l_ancien_trousseau_disparait()
    {
        var cleExistante = ChiffrementBaseLocale.ObtenirOuCreerCle(_dossier, TrousseauClesPoste.SansProtection);

        var cle = ChiffrementBaseLocale.ObtenirOuCreerCle(_dossier, TrousseauScelle);

        Assert.Equal(cleExistante, cle);
        Assert.False(File.Exists(Path.Combine(_dossier, "cle-base-locale.dat")));
        Assert.False(Directory.Exists(Path.Combine(_dossier, "cles-protection")));
        Assert.True(File.Exists(Path.Combine(_dossier, "cle-base-locale-scelle.dat")));
        Assert.Equal(cle, ChiffrementBaseLocale.ObtenirOuCreerCle(_dossier, TrousseauScelle));
    }

    [Fact]
    public void Un_passage_interrompu_apres_l_ecriture_de_la_nouvelle_cle_finit_de_supprimer_l_ancien_trousseau()
    {
        var cleExistante = ChiffrementBaseLocale.ObtenirOuCreerCle(_dossier, TrousseauClesPoste.SansProtection);
        ChiffrementBaseLocale.ObtenirOuCreerCle(_dossier, TrousseauScelle);
        // Comme si le processus s'était arrêté avant la suppression : l'ancien trousseau est encore là.
        var ancienneCle = ChiffrementBaseLocale.ObtenirOuCreerCle(_dossier, TrousseauClesPoste.SansProtection);
        Assert.NotEqual(cleExistante, ancienneCle);

        Assert.Equal(cleExistante, ChiffrementBaseLocale.ObtenirOuCreerCle(_dossier, TrousseauScelle));
        Assert.False(File.Exists(Path.Combine(_dossier, "cle-base-locale.dat")));
        Assert.False(Directory.Exists(Path.Combine(_dossier, "cles-protection")));
    }

    [Fact]
    public void Sous_windows_aucune_cle_du_trousseau_n_est_ecrite_en_clair()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "DPAPI n'existe que sous Windows.");

        ChiffrementBaseLocale.ObtenirOuCreerCle(_dossier);

        var trousseau = Path.Combine(_dossier, TrousseauClesPoste.Actuel.Nommer("cles-protection"));
        Assert.All(Directory.GetFiles(trousseau, "key-*.xml"), f => Assert.DoesNotContain("unencrypted form", File.ReadAllText(f)));
    }
}
