using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Etablissements.Queries.ObtenirEtablissement;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Etablissements;

public class ObtenirEtablissementHandlerTests
{
    [Fact]
    public async Task Handle_renvoie_le_dto_de_letablissement()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Public);
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var handler = new ObtenirEtablissementHandler(repo.Object);

        var dto = await handler.Handle(new ObtenirEtablissementQuery(etablissement.Id), CancellationToken.None);

        Assert.Equal(etablissement.Id, dto.Id);
        Assert.Equal("Complexe Scolaire Le Sahel", dto.Nom);
        Assert.Equal(Secteur.Public, dto.Secteur);
    }

    [Fact]
    public async Task Handle_renvoie_la_copie_du_pays_et_les_mentions_officielles()
    {
        var pays = new Pays("NE", new FichePays("Niger", "République du Niger", "Fraternité – Travail – Progrès", "#E05206;#FFFFFF;#0DB02B",
            "Ministère de l'Éducation nationale", "Ministère de l'Enseignement professionnel et technique", "D.R.E.S",
            ["Maradi", "Tahoua"], "XOF", "Français", null));
        var etablissement = new Etablissement(pays.Id, "Complexe Scolaire Le Sahel", Secteur.Public);
        etablissement.AppliquerPays(pays, initialiserMentions: true, DateTime.UtcNow);
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);

        var dto = await new ObtenirEtablissementHandler(repo.Object).Handle(new ObtenirEtablissementQuery(etablissement.Id), CancellationToken.None);

        Assert.Equal("Niger", dto.NomPays);
        Assert.Equal(["Maradi", "Tahoua"], dto.RegionsPays);
        Assert.Equal("#E05206;#FFFFFF;#0DB02B", dto.CouleursDrapeau);
        Assert.Equal("D.R.E.S", dto.LibelleDirectionRegionalePays);
        Assert.Equal("République du Niger", dto.IntituleEtat);
        Assert.Equal("Fraternité – Travail – Progrès", dto.DeviseNationale);
        Assert.Equal("Ministère de l'Éducation nationale", dto.MinistereGeneral);
        Assert.Equal("Ministère de l'Enseignement professionnel et technique", dto.MinistereProfessionnel);
        Assert.Equal("D.R.E.S", dto.DirectionRegionale);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_letablissement_est_introuvable()
    {
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Etablissement?)null);
        var handler = new ObtenirEtablissementHandler(repo.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ObtenirEtablissementQuery(Guid.NewGuid()), CancellationToken.None));
    }
}
