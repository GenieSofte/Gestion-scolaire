using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Eleves.Commands.CreerEleve;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Eleves;

public class CreerEleveHandlerTests
{
    private static (CreerEleveHandler handler, Mock<IEleveRepository> eleves, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Guid statutEleveId, bool statutTrouve = true, bool statutSysteme = true, Guid? statutAutreEtablissement = null)
    {
        var eleves = new Mock<IEleveRepository>();

        var statutsEleves = new Mock<IStatutEleveRepository>();
        statutsEleves.Setup(r => r.ObtenirParIdAsync(statutEleveId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(statutTrouve
                ? new StatutEleve("INSCRIT", "Inscrit", statutSysteme, statutSysteme ? null : (statutAutreEtablissement ?? etablissementId))
                : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerEleveHandler(eleves.Object, statutsEleves.Object, uow.Object);

        return (handler, eleves, uow);
    }

    [Fact]
    public async Task Handle_cree_un_eleve_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var statutEleveId = Guid.NewGuid();
        var (handler, eleves, uow) = CreerHandler(etablissementId, statutEleveId);

        var id = await handler.Handle(
            new CreerEleveCommand(etablissementId, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, "F"),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        eleves.Verify(r => r.Ajouter(It.IsAny<Eleve>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_transmet_l_adresse_a_l_eleve_cree()
    {
        var etablissementId = Guid.NewGuid();
        var statutEleveId = Guid.NewGuid();
        var (handler, eleves, _) = CreerHandler(etablissementId, statutEleveId);
        Eleve? cree = null;
        eleves.Setup(r => r.Ajouter(It.IsAny<Eleve>())).Callback<Eleve>(e => cree = e);

        await handler.Handle(
            new CreerEleveCommand(etablissementId, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, "F",
                Adresse: "Quartier Boukoki, Niamey"),
            CancellationToken.None);

        Assert.Equal("Quartier Boukoki, Niamey", cree!.Adresse);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_statut_eleve_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var statutEleveId = Guid.NewGuid();
        var (handler, eleves, _) = CreerHandler(etablissementId, statutEleveId, statutTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEleveCommand(etablissementId, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, "F"),
            CancellationToken.None));

        eleves.Verify(r => r.Ajouter(It.IsAny<Eleve>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_statut_eleve_appartient_a_un_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var autreEtablissementId = Guid.NewGuid();
        var statutEleveId = Guid.NewGuid();
        var (handler, eleves, _) = CreerHandler(etablissementId, statutEleveId, statutSysteme: false, statutAutreEtablissement: autreEtablissementId);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEleveCommand(etablissementId, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, "F"),
            CancellationToken.None));

        eleves.Verify(r => r.Ajouter(It.IsAny<Eleve>()), Times.Never);
    }
}
