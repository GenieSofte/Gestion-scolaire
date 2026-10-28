using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Photo d'élève poussée par un poste (RAPPORT.md §127.6, lot 5) : le serveur revalide l'image (un JPEG 600 × 800 cohérent avec son empreinte)
/// et l'unicité de la photo active de l'élève (deux postes hors ligne).</summary>
public class PousserChangementsPhotoEleveTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly DateTime Maintenant = new(2026, 10, 26, 9, 0, 0, DateTimeKind.Utc);

    private sealed class Contexte
    {
        public Mock<IRegistreEntitesSynchronisables> Registre { get; } = new();
        public Mock<IUnitOfWork> Uow { get; } = new();
        public Mock<IPhotosElevesRepository> Photos { get; } = new();
        public PousserChangementsHandler Handler { get; }

        public Contexte()
        {
            Uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
            var horloge = new Mock<IDateTimeProvider>();
            horloge.Setup(h => h.Maintenant).Returns(Maintenant);
            Registre.Setup(r => r.ObtenirParIdAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((EntiteBase?)null);
            Handler = new PousserChangementsHandler(
                Registre.Object, new Mock<IChangementServeurRepository>().Object, new Mock<IJournalConflitRepository>().Object,
                new Mock<IJournalAuditRepository>().Object, Uow.Object, horloge.Object, photosEleves: Photos.Object);
        }
    }

    private static byte[] Jpeg(int largeur = 600, int hauteur = 800)
    {
        var jpeg = new byte[2 + 19 + 64 + 2];
        jpeg[0] = 0xFF;
        jpeg[1] = 0xD8;
        jpeg[2] = 0xFF;
        jpeg[3] = 0xC0;
        BinaryPrimitives.WriteUInt16BigEndian(jpeg.AsSpan(4), 17);
        jpeg[6] = 8;
        BinaryPrimitives.WriteUInt16BigEndian(jpeg.AsSpan(7), (ushort)hauteur);
        BinaryPrimitives.WriteUInt16BigEndian(jpeg.AsSpan(9), (ushort)largeur);
        jpeg[^2] = 0xFF;
        jpeg[^1] = 0xD9;
        return jpeg;
    }

    private static JsonElement Json(object? valeur) => JsonSerializer.SerializeToElement(valeur);

    private static ChangementEntrantDto Creation(Guid id, byte[] contenu, string? empreinte = null)
    {
        var champs = new Dictionary<string, JsonElement>
        {
            [nameof(PhotoEleve.EleveId)] = Json(EleveId),
            [nameof(PhotoEleve.Contenu)] = Json(contenu),
            [nameof(PhotoEleve.Largeur)] = Json(600),
            [nameof(PhotoEleve.Hauteur)] = Json(800),
            [nameof(PhotoEleve.Empreinte)] = Json(empreinte ?? Convert.ToHexStringLower(SHA256.HashData(contenu))),
            [nameof(PhotoEleve.DeposeLe)] = Json(Maintenant),
        };
        return new ChangementEntrantDto(Guid.NewGuid(), "photoeleve", id, "Creation", champs, champs.Keys.ToDictionary(k => k, _ => Maintenant));
    }

    private static PousserChangementsCommand Commande(ChangementEntrantDto changement) =>
        new(EtablissementId, Guid.NewGuid(), [changement], VersionProtocole: 2, Permissions: ["eleve.creer"]);

    [Fact]
    public async Task Une_photo_prise_avec_l_eleve_est_appliquee()
    {
        var c = new Contexte();

        var resultats = await c.Handler.Handle(Commande(Creation(Guid.NewGuid(), Jpeg())), CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        c.Registre.Verify(r => r.Ajouter(It.Is<EntiteBase>(e => e is PhotoEleve)), Times.Once);
    }

    [Fact]
    public async Task Une_image_qui_n_est_pas_un_JPEG_600_x_800_est_refusee()
    {
        var c = new Contexte();

        var autre = await c.Handler.Handle(Commande(Creation(Guid.NewGuid(), new byte[64])), CancellationToken.None);
        var taille = await c.Handler.Handle(Commande(Creation(Guid.NewGuid(), Jpeg(1200, 1600))), CancellationToken.None);

        Assert.Equal("La photo de l'élève n'est pas une image JPEG valide.", autre[0].Motif);
        Assert.Equal("La photo de l'élève doit mesurer 600 × 800 pixels.", taille[0].Motif);
    }

    [Fact]
    public async Task Une_empreinte_qui_ne_correspond_pas_est_refusee()
    {
        var c = new Contexte();

        var resultats = await c.Handler.Handle(Commande(Creation(Guid.NewGuid(), Jpeg(), new string('0', 64))), CancellationToken.None);

        Assert.Equal("La photo de l'élève est incohérente : déposez-la de nouveau.", resultats[0].Motif);
    }

    [Fact]
    public async Task Une_seconde_photo_prise_sur_un_autre_poste_est_refusee_avec_un_motif_clair()
    {
        var c = new Contexte();
        var id = Guid.NewGuid();
        c.Photos.Setup(p => p.ExisteAutreActiveAsync(EtablissementId, EleveId, id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var resultats = await c.Handler.Handle(Commande(Creation(id, Jpeg())), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        Assert.Equal("L'élève a déjà une photo : remplacez la photo existante plutôt que d'en ajouter une seconde.", resultats[0].Motif);
    }
}
