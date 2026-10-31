using System;
using System.IO;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.Views.Documents;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>« Imprimer » un bulletin (RAPPORT.md §122) : le PDF de l'export est déposé dans un dossier temporaire, puis ouvert dans le
/// lecteur PDF du système. Ces tests couvrent ce qui ne dépend pas du système : le dépôt du fichier, son nom, le ménage des anciennes
/// impressions et les messages. L'ouverture du lecteur elle-même n'est pas testable sans écran.</summary>
public sealed class ImpressionBulletinsTests : IDisposable
{
    private readonly string _dossier = Path.Combine(Path.GetTempPath(), "GenieSoftTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dossier)) Directory.Delete(_dossier, recursive: true);
    }

    private static MemoryStream Pdf(string contenu = "%PDF-1.4 bulletin") => new(System.Text.Encoding.ASCII.GetBytes(contenu));

    private async Task<string> DeposerAsync(string nom, DateTimeOffset? maintenant = null)
    {
        await using var contenu = Pdf();
        return await FichiersImpressionBulletins.EcrireAsync(contenu, nom, _dossier, maintenant);
    }

    [Fact]
    public async Task Le_pdf_est_depose_dans_son_propre_sous_dossier_sous_son_nom()
    {
        var chemin = await DeposerAsync("bulletin-souley-ibrahim-semestre-1-2025-2026.pdf");

        Assert.Equal("bulletin-souley-ibrahim-semestre-1-2025-2026.pdf", Path.GetFileName(chemin));
        Assert.Equal("%PDF-1.4 bulletin", await File.ReadAllTextAsync(chemin));
        var sousDossier = Directory.GetParent(chemin)!;
        Assert.Equal(_dossier, sousDossier.Parent!.FullName);
        Assert.Equal(32, sousDossier.Name.Length);
    }

    [Fact]
    public async Task Deux_impressions_du_meme_nom_ne_s_ecrasent_pas()
    {
        var premiere = await DeposerAsync("bulletins-6eme-a.pdf");
        var seconde = await DeposerAsync("bulletins-6eme-a.pdf");

        Assert.NotEqual(premiere, seconde);
        Assert.True(File.Exists(premiere));
        Assert.True(File.Exists(seconde));
    }

    [Theory]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData("dossier/sous-dossier/bulletin.pdf", "bulletin.pdf")]
    [InlineData(@"C:\Utilisateurs\kader\bulletin.pdf", "bulletin.pdf")]
    [InlineData("  bulletin.pdf  ", "bulletin.pdf")]
    [InlineData("", "bulletins.pdf")]
    [InlineData("   ", "bulletins.pdf")]
    [InlineData("..", "bulletins.pdf")]
    [InlineData("/", "bulletins.pdf")]
    public async Task Le_nom_est_reduit_a_un_nom_de_fichier_simple_et_reste_dans_le_dossier(string demande, string attendu)
    {
        var chemin = await DeposerAsync(demande);

        Assert.Equal(attendu, Path.GetFileName(chemin));
        Assert.StartsWith(_dossier + Path.DirectorySeparatorChar, chemin, StringComparison.Ordinal);
        Assert.Equal(_dossier, Directory.GetParent(chemin)!.Parent!.FullName);
    }

    [Fact]
    public void Les_impressions_de_plus_d_un_jour_sont_supprimees_les_recentes_restent()
    {
        var maintenant = new DateTimeOffset(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);
        var ancienne = Directory.CreateDirectory(Path.Combine(_dossier, "ancienne"));
        var recente = Directory.CreateDirectory(Path.Combine(_dossier, "recente"));
        File.WriteAllText(Path.Combine(ancienne.FullName, "a.pdf"), "a");
        File.WriteAllText(Path.Combine(recente.FullName, "r.pdf"), "r");
        Directory.SetLastWriteTimeUtc(ancienne.FullName, maintenant.UtcDateTime - TimeSpan.FromHours(25));
        Directory.SetLastWriteTimeUtc(recente.FullName, maintenant.UtcDateTime - TimeSpan.FromHours(23));

        FichiersImpressionBulletins.Purger(_dossier, maintenant);

        Assert.False(Directory.Exists(ancienne.FullName));
        Assert.True(File.Exists(Path.Combine(recente.FullName, "r.pdf")));
    }

    [Fact]
    public async Task Chaque_depot_fait_le_menage_mais_garde_le_fichier_qu_il_vient_d_ecrire()
    {
        var maintenant = new DateTimeOffset(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);
        var ancienne = Directory.CreateDirectory(Path.Combine(_dossier, "ancienne"));
        Directory.SetLastWriteTimeUtc(ancienne.FullName, maintenant.UtcDateTime - TimeSpan.FromDays(3));

        var chemin = await DeposerAsync("bulletin.pdf", maintenant);

        Assert.False(Directory.Exists(ancienne.FullName));
        Assert.True(File.Exists(chemin));
    }

    [Fact]
    public void Un_dossier_qui_n_existe_pas_encore_n_est_pas_une_erreur_au_menage()
    {
        FichiersImpressionBulletins.Purger(Path.Combine(_dossier, "absent"), DateTimeOffset.UtcNow);

        Assert.False(Directory.Exists(_dossier));
    }

    [Fact]
    public void Le_dossier_par_defaut_est_sous_GenieSoft_dans_le_profil_local()
    {
        // AUDIT W4 : plus dans le dossier temporaire commun, mais sous %LOCALAPPDATA%\GenieSoft.
        var dossier = FichiersImpressionBulletins.DossierParDefaut;

        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), dossier, StringComparison.Ordinal);
        Assert.EndsWith(Path.Combine("GenieSoft", "impressions"), dossier, StringComparison.Ordinal);
    }

    // =====================================================================================================
    // Messages
    // =====================================================================================================

    [Fact]
    public void Le_message_dit_que_le_lecteur_est_ouvert_et_comment_imprimer()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        var page = ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu, eleve));

        var unEleve = ExportBulletins.PourEleve(FormatExportBulletin.Pdf, page, "Semestre 1");
        var classe = ExportBulletins.PourClasse(FormatExportBulletin.Pdf, new PagesBulletinsClasse("6ème A", "Semestre 1", [page, page], []));

        Assert.Equal("Le bulletin de SOULEY Ibrahim est ouvert dans votre lecteur PDF : lancez l'impression depuis ce lecteur (Ctrl+P).",
            unEleve.MessageImpression());
        Assert.Equal("Les 2 bulletins de 6ème A sont ouverts dans votre lecteur PDF : lancez l'impression depuis ce lecteur (Ctrl+P).",
            classe.MessageImpression());
    }

    [Fact]
    public void Le_message_nomme_les_eleves_dont_le_bulletin_n_est_pas_dans_le_pdf()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        var page = ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu, eleve));

        var seul = ExportBulletins.PourClasse(FormatExportBulletin.Pdf, new PagesBulletinsClasse("6ème A", "Semestre 1", [page, page], ["Kader Issa"]));
        var plusieurs = seul with { ElevesAbsents = ["Kader Issa", "Awa Sani"] };

        Assert.EndsWith("Kader Issa n'y figure pas : cet élève n'est plus inscrit dans la classe.", seul.MessageImpression());
        Assert.EndsWith("2 élèves n'y figurent pas, car ils ne sont plus inscrits dans la classe : Kader Issa, Awa Sani.", plusieurs.MessageImpression());
    }
}
