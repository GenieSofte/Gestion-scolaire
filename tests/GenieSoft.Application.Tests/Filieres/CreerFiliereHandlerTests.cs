using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Filieres.Commands.CreerFiliere;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Filieres;

public class CreerFiliereHandlerTests
{
    [Fact]
    public async Task Handle_cree_une_filiere_avec_un_type_filiere_systeme()
    {
        var etablissementId = Guid.NewGuid();
        var typeFiliereId = Guid.NewGuid();
        var repo = new Mock<IFiliereRepository>();
        var typesFilieres = new Mock<ITypeFiliereRepository>();
        typesFilieres.Setup(r => r.ObtenirParIdAsync(typeFiliereId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFiliere("SERIE_C", "Série C", systeme: true, etablissementId: null));
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerFiliereHandler(repo.Object, typesFilieres.Object, uow.Object);

        var id = await handler.Handle(
            new CreerFiliereCommand(etablissementId, "Série C - Terminale", typeFiliereId),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<Filiere>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_type_filiere_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var typeFiliereId = Guid.NewGuid();
        var repo = new Mock<IFiliereRepository>();
        var typesFilieres = new Mock<ITypeFiliereRepository>();
        typesFilieres.Setup(r => r.ObtenirParIdAsync(typeFiliereId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TypeFiliere?)null);
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerFiliereHandler(repo.Object, typesFilieres.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerFiliereCommand(etablissementId, "Série C - Terminale", typeFiliereId),
            CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<Filiere>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_type_filiere_appartient_a_un_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var autreEtablissementId = Guid.NewGuid();
        var typeFiliereId = Guid.NewGuid();
        var repo = new Mock<IFiliereRepository>();
        var typesFilieres = new Mock<ITypeFiliereRepository>();
        typesFilieres.Setup(r => r.ObtenirParIdAsync(typeFiliereId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFiliere("LOCAL", "Filière locale", systeme: false, etablissementId: autreEtablissementId));
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerFiliereHandler(repo.Object, typesFilieres.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerFiliereCommand(etablissementId, "Filière locale", typeFiliereId),
            CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<Filiere>()), Times.Never);
    }
}
