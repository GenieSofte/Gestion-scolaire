using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.DocumentsGeneres.Commands.CreerDocumentGenere;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.DocumentsGeneres;

public class CreerDocumentGenereHandlerTests
{
    private static (CreerDocumentGenereHandler handler, Mock<IDocumentGenereRepository> documents, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Guid eleveId, bool eleveTrouve = true)
    {
        var documents = new Mock<IDocumentGenereRepository>();

        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(r => r.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve
                ? new Eleve(etablissementId, "MAT-001", "Amina", "Souley", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid())
                : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerDocumentGenereHandler(documents.Object, eleves.Object, uow.Object);

        return (handler, documents, uow);
    }

    [Fact]
    public async Task Handle_cree_un_document_genere_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var generePar = Guid.NewGuid();
        var (handler, documents, uow) = CreerHandler(etablissementId, eleveId);

        var id = await handler.Handle(
            new CreerDocumentGenereCommand(etablissementId, eleveId, "certificat_scolarite", generePar),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        documents.Verify(r => r.Ajouter(It.Is<DocumentGenere>(d => d.Id == id && d.TypeDocument == "certificat_scolarite" && d.GenerePar == generePar)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_leleve_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var (handler, documents, uow) = CreerHandler(etablissementId, eleveId, eleveTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerDocumentGenereCommand(etablissementId, eleveId, "certificat_scolarite", null),
            CancellationToken.None));

        documents.Verify(r => r.Ajouter(It.IsAny<DocumentGenere>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
