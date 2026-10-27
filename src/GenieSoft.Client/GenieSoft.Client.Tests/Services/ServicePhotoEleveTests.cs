using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Photos des élèves dans la base chiffrée du poste (RAPPORT.md §127.6, lot 5) : préparer sans enregistrer, poser, remplacer (même ligne,
/// droit de modifier la fiche), retirer, lire en data URI, et reprendre les anciennes photos en clair du dossier « photos ».</summary>
[Collection("État applicatif statique séquentiel")]
public class ServicePhotoEleveTests : IDisposable
{
    private readonly string _dossier = Path.Combine(Path.GetTempPath(), $"geniesoft-photos-{Guid.NewGuid():N}");

    public ServicePhotoEleveTests() => SessionUtilisateur.Fermer();

    public void Dispose()
    {
        SessionUtilisateur.Fermer();
        if (Directory.Exists(_dossier)) Directory.Delete(_dossier, recursive: true);
    }

    private static byte[] Photo(int largeur = 900, int hauteur = 1200, SKColor? couleur = null)
    {
        using var bitmap = new SKBitmap(largeur, hauteur);
        using (var toile = new SKCanvas(bitmap)) toile.Clear(couleur ?? new SKColor(180, 140, 120));
        using var image = SKImage.FromBitmap(bitmap);
        using var donnees = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return donnees.ToArray();
    }

    private static byte[] Normalisee(SKColor? couleur = null) => TraitementPhotoEleve.Traiter(Photo(couleur: couleur)).Jpeg!;

    /// <summary>Un établissement et un élève dans la base de test ; la session porte <paramref name="permissions"/>.</summary>
    private static async Task<(Guid EtablissementId, Eleve Eleve)> PreparerAsync(string? photoNomFichier = null, params string[] permissions)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        var statut = new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, etablissement.Id, true);
        var eleve = new Eleve(etablissement.Id, $"M{Guid.NewGuid():N}"[..10], "Awa", "Kader", new DateTime(2012, 4, 9), statut.Id,
            photoNomFichier: photoNomFichier);
        contexte.Etablissements.Add(etablissement);
        contexte.StatutsEleves.Add(statut);
        contexte.Eleves.Add(eleve);
        await contexte.SaveChangesAsync(ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", permissions);
        return (etablissement.Id, eleve);
    }

    [Fact]
    public async Task Preparer_normalise_sans_rien_enregistrer()
    {
        using var flux = new MemoryStream(Photo(3000, 4000));

        var jpeg = await new ServicePhotoEleve(_dossier).PreparerAsync(flux, "IMG_0042.jpg", TestContext.Current.CancellationToken);

        Assert.Equal((600, 800), PhotoEleve.Verifier(jpeg));
    }

    [Fact]
    public async Task Preparer_refuse_un_fichier_qui_n_est_pas_une_photo_en_le_nommant()
    {
        using var flux = new MemoryStream("pas une image"u8.ToArray());

        var erreur = await Assert.ThrowsAsync<PhotoInvalideException>(() =>
            new ServicePhotoEleve(_dossier).PreparerAsync(flux, "devoir.pdf", TestContext.Current.CancellationToken));

        Assert.Equal("« devoir.pdf » n'est pas une photo JPEG ou PNG : choisissez la photo de l'élève.", erreur.Message);
    }

    [Fact]
    public async Task Enregistrer_puis_remplacer_garde_une_seule_photo_lue_en_data_uri()
    {
        var ct = TestContext.Current.CancellationToken;
        var (etablissementId, eleve) = await PreparerAsync(null, CodesPermission.EleveModifier);
        var service = new ServicePhotoEleve(_dossier);
        var seconde = Normalisee(SKColors.DarkBlue);

        await service.EnregistrerAsync(eleve.Id, Normalisee(), ct);
        await service.EnregistrerAsync(eleve.Id, seconde, ct);

        Assert.Equal(ServicePhotoEleve.DataUri(seconde), await service.ObtenirAsync(eleve.Id, ct));
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Single(await contexte.PhotosEleves.Where(p => p.EtablissementId == etablissementId).ToListAsync(ct));
    }

    [Fact]
    public async Task Sans_le_droit_de_modifier_la_fiche_la_photo_existante_ne_change_pas()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, eleve) = await PreparerAsync();
        var service = new ServicePhotoEleve(_dossier);
        var premiere = Normalisee();
        await service.EnregistrerAsync(eleve.Id, premiere, ct); // la première photo vient avec l'élève : aucun droit requis

        await Assert.ThrowsAsync<DomainException>(() => service.EnregistrerAsync(eleve.Id, Normalisee(SKColors.DarkBlue), ct));
        await Assert.ThrowsAsync<DomainException>(() => service.RetirerAsync(eleve.Id, ct));

        Assert.Equal(ServicePhotoEleve.DataUri(premiere), await service.ObtenirAsync(eleve.Id, ct));
    }

    [Fact]
    public async Task Retirer_rend_l_eleve_sans_photo()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, eleve) = await PreparerAsync(null, CodesPermission.EleveModifier);
        var service = new ServicePhotoEleve(_dossier);
        await service.EnregistrerAsync(eleve.Id, Normalisee(), ct);

        await service.RetirerAsync(eleve.Id, ct);

        Assert.Null(await service.ObtenirAsync(eleve.Id, ct));
        Assert.Empty(await service.ObtenirPlusieursAsync([eleve.Id], ct));
    }

    [Fact]
    public async Task Les_anciennes_photos_en_clair_sont_reprises_dans_la_base_puis_effacees()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, eleve) = await PreparerAsync("ancienne.jpg");
        Directory.CreateDirectory(Path.Combine(_dossier, "photos"));
        var fichier = Path.Combine(_dossier, "photos", "ancienne.jpg");
        await File.WriteAllBytesAsync(fichier, Photo(), ct);
        var service = new ServicePhotoEleve(_dossier);

        var reprises = await service.ReprendreFichiersAsync(ct);

        Assert.Equal(1, reprises);
        Assert.False(File.Exists(fichier));
        Assert.StartsWith("data:image/jpeg;base64,", await service.ObtenirAsync(eleve.Id, ct));
        Assert.Equal(0, await service.ReprendreFichiersAsync(ct)); // une seconde fois : rien à faire
    }

    [Theory]
    [InlineData("../../.ssh/id_rsa")]
    [InlineData("..\\secret.jpg")]
    public async Task Un_nom_de_fichier_falsifie_n_est_jamais_lu(string nomFalsifie)
    {
        await PreparerAsync(nomFalsifie);

        Assert.Equal(0, await new ServicePhotoEleve(_dossier).ReprendreFichiersAsync(TestContext.Current.CancellationToken));
    }
}
