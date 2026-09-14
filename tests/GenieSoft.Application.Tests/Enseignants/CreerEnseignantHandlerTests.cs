using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Enseignants.Commands.CreerEnseignant;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Enseignants;

public class CreerEnseignantHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_enseignant_avec_un_statut_systeme()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null));
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerEnseignantHandler(repo.Object, statutsEnseignants.Object, uow.Object);

        var id = await handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, "ENS-001", "M", "90000000", "CAPES", "Mathématiques"),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<Enseignant>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_statut_enseignant_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatutEnseignant?)null);
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerEnseignantHandler(repo.Object, statutsEnseignants.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, null, null, null, null, null),
            CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<Enseignant>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_statut_enseignant_appartient_a_un_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var autreEtablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("LOCAL", "Statut local", systeme: false, etablissementId: autreEtablissementId));
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerEnseignantHandler(repo.Object, statutsEnseignants.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, null, null, null, null, null),
            CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<Enseignant>()), Times.Never);
    }
}
