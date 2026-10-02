using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

public class ServicePhotoEleveTests
{
    // Signatures binaires réelles (magic bytes) — pas de vraie image décodable
    // nécessaire, EnregistrerAsync ne lit jamais le pixel, seulement l'entête.
    private static readonly byte[] EnteteJpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];
    private static readonly byte[] EntetePng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];

    private static string CreerDossierTemporaire()
    {
        var dossier = Path.Combine(Path.GetTempPath(), $"geniesoft-photos-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dossier);
        return dossier;
    }

    [Fact]
    public async Task EnregistrerAsync_un_jpeg_valide_cree_un_fichier_jpg_sur_disque()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var service = new ServicePhotoEleve(dossier);
            using var contenu = new MemoryStream(EnteteJpeg);

            var nomFichier = await service.EnregistrerAsync(contenu, "photo.jpg", TestContext.Current.CancellationToken);

            Assert.EndsWith(".jpg", nomFichier);
            Assert.True(File.Exists(Path.Combine(dossier, "photos", nomFichier)));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task EnregistrerAsync_un_png_valide_cree_un_fichier_png_sur_disque()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var service = new ServicePhotoEleve(dossier);
            using var contenu = new MemoryStream(EntetePng);

            var nomFichier = await service.EnregistrerAsync(contenu, "photo.png", TestContext.Current.CancellationToken);

            Assert.EndsWith(".png", nomFichier);
            Assert.True(File.Exists(Path.Combine(dossier, "photos", nomFichier)));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task EnregistrerAsync_refuse_un_format_qui_n_est_ni_jpg_ni_png()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var service = new ServicePhotoEleve(dossier);
            using var contenu = new MemoryStream("ceci n'est pas une image"u8.ToArray());

            var exception = await Assert.ThrowsAsync<PhotoInvalideException>(
                () => service.EnregistrerAsync(contenu, "document.pdf", TestContext.Current.CancellationToken));

            Assert.Contains("document.pdf", exception.Message);
            Assert.Contains("JPG ou PNG", exception.Message);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task EnregistrerAsync_refuse_une_photo_de_plus_de_5_mo()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var service = new ServicePhotoEleve(dossier);
            var octetsTropGros = new byte[5 * 1024 * 1024 + 1];
            EnteteJpeg.CopyTo(octetsTropGros, 0);
            using var contenu = new MemoryStream(octetsTropGros);

            var exception = await Assert.ThrowsAsync<PhotoInvalideException>(
                () => service.EnregistrerAsync(contenu, "grande-photo.jpg", TestContext.Current.CancellationToken));

            Assert.Contains("5 Mo", exception.Message);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void ResoudreChemin_sans_nom_de_fichier_retourne_null()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var service = new ServicePhotoEleve(dossier);

            Assert.Null(service.ResoudreChemin(null));
            Assert.Null(service.ResoudreChemin(""));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void ResoudreChemin_pour_un_fichier_jamais_enregistre_retourne_null_sans_lever()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var service = new ServicePhotoEleve(dossier);

            Assert.Null(service.ResoudreChemin("inexistant.jpg"));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    /// <summary>RAPPORT.md §39.13 (défense en profondeur) : PhotoNomFichier
    /// arrive aussi par synchronisation depuis un autre poste — un nom
    /// falsifié contenant un séparateur de chemin ou ".." ne doit jamais
    /// atteindre Path.Combine, même si aucun chemin connu ne l'exploite
    /// aujourd'hui (EnregistrerAsync ne génère que des Guid.NewGuid()).</summary>
    [Theory]
    [InlineData("../../.ssh/id_rsa")]
    [InlineData("..\\..\\config.json")]
    [InlineData("sous-dossier/photo.jpg")]
    [InlineData("sous-dossier\\photo.jpg")]
    public void ResoudreChemin_rejette_un_nom_de_fichier_contenant_un_separateur_de_chemin(string nomFichierFalsifie)
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var service = new ServicePhotoEleve(dossier);

            Assert.Null(service.ResoudreChemin(nomFichierFalsifie));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task ResoudreChemin_apres_enregistrement_retourne_le_chemin_reel()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var service = new ServicePhotoEleve(dossier);
            using var contenu = new MemoryStream(EnteteJpeg);
            var nomFichier = await service.EnregistrerAsync(contenu, "photo.jpg", TestContext.Current.CancellationToken);

            var chemin = service.ResoudreChemin(nomFichier);

            Assert.NotNull(chemin);
            Assert.True(File.Exists(chemin));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }
}
