using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.DocumentsGeneres.Commands.SupprimerDocumentGenere;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.DocumentsGeneres;

public class SupprimerDocumentGenereHandlerTests
{
    private static (SupprimerDocumentGenereHandler handler, Mock<IDocumentGenereRepository> documents, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Guid documentId, DocumentGenere? documentTrouve)
    {
        var documents = new Mock<IDocumentGenereRepository>();
        documents.Setup(r => r.ObtenirParIdAsync(documentId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documentTrouve);

        var uow = new Mock<IUnitOfWork>();
        var handler = new SupprimerDocumentGenereHandler(documents.Object, uow.Object);

        return (handler, documents, uow);
    }

    [Fact]
    public async Task Handle_supprime_le_document_genere_existant()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var document = new DocumentGenere(etablissementId, eleveId, "certificat_scolarite");
        var (handler, documents, uow) = CreerHandler(etablissementId, document.Id, document);

        await handler.Handle(new SupprimerDocumentGenereCommand(etablissementId, document.Id), CancellationToken.None);

        documents.Verify(r => r.Supprimer(document), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_document_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var documentId = Guid.NewGuid();
        var (handler, documents, uow) = CreerHandler(etablissementId, documentId, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new SupprimerDocumentGenereCommand(etablissementId, documentId), CancellationToken.None));

        documents.Verify(r => r.Supprimer(It.IsAny<DocumentGenere>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
