using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Signature ou cachet poussés par un poste (RAPPORT.md §127.5, lot 4) : le serveur revalide le droit de la direction, l'image (un PNG
/// cohérent avec ses dimensions et son empreinte) et l'unicité de l'image active de chaque type (deux postes hors ligne).</summary>
public class PousserChangementsVisuelOfficielTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();
    private static readonly DateTime Maintenant = new(2026, 10, 26, 9, 0, 0, DateTimeKind.Utc);

    private sealed class Contexte
    {
        public Mock<IRegistreEntitesSynchronisables> Registre { get; } = new();
        public Mock<IUnitOfWork> Uow { get; } = new();
        public Mock<IVisuelsOfficielsRepository> Visuels { get; } = new();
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
                new Mock<IJournalAuditRepository>().Object, Uow.Object, horloge.Object, visuelsOfficiels: Visuels.Object);
        }
    }

    private static byte[] Png(int largeur = 400, int hauteur = 160)
    {
        var png = new byte[8 + 25 + 64];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(png, 0);
        BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(8), 13);
        "IHDR"u8.CopyTo(png.AsSpan(12));
        BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(16), (uint)largeur);
        BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(20), (uint)hauteur);
        return png;
    }

    private static JsonElement Json(object? valeur) => JsonSerializer.SerializeToElement(valeur);

    private static ChangementEntrantDto Creation(Guid id, byte[] contenu, int largeur = 400, int hauteur = 160, string? empreinte = null)
    {
        var champs = new Dictionary<string, JsonElement>
        {
            [nameof(VisuelOfficiel.Type)] = Json(TypeVisuelOfficiel.Cachet),
            [nameof(VisuelOfficiel.Contenu)] = Json(contenu),
            [nameof(VisuelOfficiel.Largeur)] = Json(largeur),
            [nameof(VisuelOfficiel.Hauteur)] = Json(hauteur),
            [nameof(VisuelOfficiel.Empreinte)] = Json(empreinte ?? Convert.ToHexStringLower(SHA256.HashData(contenu))),
            [nameof(VisuelOfficiel.DeposeLe)] = Json(Maintenant),
        };
        return new ChangementEntrantDto(Guid.NewGuid(), "visuelofficiel", id, "Creation", champs, champs.Keys.ToDictionary(k => k, _ => Maintenant));
    }

    private static PousserChangementsCommand Commande(ChangementEntrantDto changement, params string[] permissions) =>
        new(EtablissementId, Guid.NewGuid(), [changement], VersionProtocole: 2, Permissions: permissions);

    [Fact]
    public async Task Un_cachet_depose_par_la_direction_est_applique()
    {
        var c = new Contexte();

        var resultats = await c.Handler.Handle(Commande(Creation(Guid.NewGuid(), Png()), "etablissement.signature_gerer"), CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        c.Registre.Verify(r => r.Ajouter(It.Is<EntiteBase>(e => e is VisuelOfficiel)), Times.Once);
    }

    [Fact]
    public async Task Sans_le_droit_de_la_direction_le_depot_est_refuse()
    {
        var c = new Contexte();

        var resultats = await c.Handler.Handle(Commande(Creation(Guid.NewGuid(), Png()), "etablissement.modifier"), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        c.Registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task Une_image_qui_n_est_pas_un_PNG_est_refusee()
    {
        var c = new Contexte();
        var faux = new byte[64];
        faux[0] = 0xFF;

        var resultats = await c.Handler.Handle(Commande(Creation(Guid.NewGuid(), faux), "etablissement.signature_gerer"), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        Assert.Equal("L'image du cachet n'est pas une image PNG valide.", resultats[0].Motif);
    }

    [Fact]
    public async Task Une_empreinte_ou_des_dimensions_qui_ne_correspondent_pas_sont_refusees()
    {
        var c = new Contexte();

        var empreinte = await c.Handler.Handle(
            Commande(Creation(Guid.NewGuid(), Png(), empreinte: new string('0', 64)), "etablissement.signature_gerer"), CancellationToken.None);
        var dimensions = await c.Handler.Handle(
            Commande(Creation(Guid.NewGuid(), Png(), largeur: 50), "etablissement.signature_gerer"), CancellationToken.None);

        Assert.Equal("L'image du cachet est incohérente : déposez-la de nouveau.", empreinte[0].Motif);
        Assert.Equal("Rejete", dimensions[0].Statut);
    }

    [Fact]
    public async Task Un_second_cachet_depose_sur_un_autre_poste_est_refuse_avec_un_motif_clair()
    {
        var c = new Contexte();
        var id = Guid.NewGuid();
        c.Visuels.Setup(v => v.ExisteAutreActifAsync(EtablissementId, TypeVisuelOfficiel.Cachet, id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var resultats = await c.Handler.Handle(Commande(Creation(id, Png()), "etablissement.signature_gerer"), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        Assert.Equal("L'établissement a déjà le cachet : remplacez l'image existante plutôt que d'en déposer une seconde.", resultats[0].Motif);
    }
}
