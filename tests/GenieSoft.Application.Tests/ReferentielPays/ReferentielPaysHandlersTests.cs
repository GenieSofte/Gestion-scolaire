using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.ReferentielPays.Commands.CreerPays;
using GenieSoft.Application.ReferentielPays.Commands.ModifierPays;
using GenieSoft.Application.ReferentielPays.Queries.ObtenirReferentielPays;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.ReferentielPays;

/// <summary>Référentiel des pays géré depuis le dashboard de contrôle (RAPPORT.md §127.10).</summary>
public class ReferentielPaysHandlersTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 23, 9, 0, 0, DateTimeKind.Utc);

    private static FichePays FicheMali(string intitule = "République du Mali", IReadOnlyList<string>? regions = null) =>
        new("Mali", intitule, "Un peuple – Un but – Une foi", "#14B53A;#FCD116;#CE1126",
            "Ministère de l'Éducation nationale", null, "AE", regions ?? ["Bamako", "Kayes"], "XOF", "Français", "DEC");

    private static Mock<IDateTimeProvider> Horloge()
    {
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        return horloge;
    }

    [Fact]
    public async Task CreerPays_ajoute_la_fiche_et_l_enregistre()
    {
        var pays = new Mock<IPaysRepository>();
        var uow = new Mock<IUnitOfWork>();
        Pays? ajoute = null;
        pays.Setup(r => r.Ajouter(It.IsAny<Pays>())).Callback<Pays>(p => ajoute = p);

        var id = await new CreerPaysHandler(pays.Object, uow.Object).Handle(new CreerPaysCommand("ml", FicheMali()), CancellationToken.None);

        Assert.NotNull(ajoute);
        Assert.Equal(id, ajoute.Id);
        Assert.Equal("ML", ajoute.Code);
        Assert.Equal("République du Mali", ajoute.IntituleEtat);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreerPays_refuse_un_code_deja_pris()
    {
        var pays = new Mock<IPaysRepository>();
        pays.Setup(r => r.ObtenirParCodeAsync("ML", It.IsAny<CancellationToken>())).ReturnsAsync(new Pays("ML", FicheMali()));
        var uow = new Mock<IUnitOfWork>();

        var erreur = await Assert.ThrowsAsync<PaysDejaExistantException>(() =>
            new CreerPaysHandler(pays.Object, uow.Object).Handle(new CreerPaysCommand("ML", FicheMali()), CancellationToken.None));

        Assert.Contains("ML", erreur.Message);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ModifierPays_met_a_jour_la_fiche_et_la_copie_des_etablissements_sans_toucher_a_leurs_mentions()
    {
        var mali = new Pays("ML", FicheMali());
        var ecole = new Etablissement(mali.Id, "Lycée de Kayes", Secteur.Public);
        ecole.AppliquerPays(mali, initialiserMentions: true, Maintenant);
        ecole.ModifierMentionsOfficielles("République du Mali", null, "Ministère de l'Éducation (saisi par l'école)", null, "AE / Kayes", Maintenant);

        var pays = new Mock<IPaysRepository>();
        pays.Setup(r => r.ObtenirParCodeAsync("ML", It.IsAny<CancellationToken>())).ReturnsAsync(mali);
        var etablissements = new Mock<IEtablissementsParPaysRepository>();
        etablissements.Setup(r => r.ObtenirParPaysAsync(mali.Id, It.IsAny<CancellationToken>())).ReturnsAsync([ecole]);
        var uow = new Mock<IUnitOfWork>();

        var nombre = await new ModifierPaysHandler(pays.Object, etablissements.Object, Horloge().Object, uow.Object)
            .Handle(new ModifierPaysCommand("ml", FicheMali(regions: ["Bamako", "Kayes", "Sikasso"])), CancellationToken.None);

        Assert.Equal(1, nombre);
        Assert.Equal(["Bamako", "Kayes", "Sikasso"], mali.ListeRegions);
        Assert.Equal(["Bamako", "Kayes", "Sikasso"], ecole.ListeRegionsPays);
        Assert.Equal("Ministère de l'Éducation (saisi par l'école)", ecole.MinistereGeneral);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ModifierPays_signale_un_pays_inconnu()
    {
        var pays = new Mock<IPaysRepository>();
        var uow = new Mock<IUnitOfWork>();

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            new ModifierPaysHandler(pays.Object, new Mock<IEtablissementsParPaysRepository>().Object, Horloge().Object, uow.Object)
                .Handle(new ModifierPaysCommand("ZZ", FicheMali()), CancellationToken.None));

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenirReferentielPays_renvoie_les_fiches_triees_par_nom()
    {
        var pays = new Mock<IPaysRepository>();
        pays.Setup(r => r.ObtenirTousAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new Pays("NE", FicheMali() with { Nom = "Niger", IntituleEtat = "République du Niger" }),
            new Pays("ML", FicheMali()),
        ]);

        var fiches = await new ObtenirReferentielPaysHandler(pays.Object).Handle(new ObtenirReferentielPaysQuery(), CancellationToken.None);

        Assert.Equal(["Mali", "Niger"], fiches.Select(f => f.Nom));
        Assert.Equal(["Bamako", "Kayes"], fiches[0].Regions);
        Assert.Equal("#14B53A;#FCD116;#CE1126", fiches[0].CouleursDrapeau);
    }
}
