using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.DocumentsEleve.Commands.CreerDocumentEleve;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.DocumentsEleve;

public class CreerDocumentEleveHandlerTests
{
    private static CreerDocumentEleveHandler CreerHandler(
        Mock<IDocumentEleveRepository> documents, Mock<IEleveRepository> eleves, Mock<ITypeDocumentRepository> types, Mock<IUnitOfWork> uow,
        bool eleveTrouve = true, bool typeTrouve = true, bool typeSysteme = true, Guid? typeAutreEtablissement = null)
    {
        eleves.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve ? new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", DateTime.UtcNow, Guid.NewGuid()) : null);
        types.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(typeTrouve ? new TypeDocument("Acte de naissance", true, typeSysteme, typeSysteme ? null : (typeAutreEtablissement ?? Guid.NewGuid())) : null);

        return new CreerDocumentEleveHandler(documents.Object, eleves.Object, types.Object, uow.Object);
    }

    [Fact]
    public async Task Handle_cree_un_document_et_retourne_son_identifiant()
    {
        var documents = new Mock<IDocumentEleveRepository>();
        var eleves = new Mock<IEleveRepository>();
        var types = new Mock<ITypeDocumentRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(documents, eleves, types, uow);
        var commande = new CreerDocumentEleveCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true, "/documents/acte.pdf");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        documents.Verify(r => r.Ajouter(It.IsAny<DocumentEleve>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_leleve_nappartient_pas_a_letablissement()
    {
        var documents = new Mock<IDocumentEleveRepository>();
        var eleves = new Mock<IEleveRepository>();
        var types = new Mock<ITypeDocumentRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(documents, eleves, types, uow, eleveTrouve: false);
        var commande = new CreerDocumentEleveCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), false, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        documents.Verify(r => r.Ajouter(It.IsAny<DocumentEleve>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_le_type_document_est_introuvable()
    {
        var documents = new Mock<IDocumentEleveRepository>();
        var eleves = new Mock<IEleveRepository>();
        var types = new Mock<ITypeDocumentRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(documents, eleves, types, uow, typeTrouve: false);
        var commande = new CreerDocumentEleveCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), false, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        documents.Verify(r => r.Ajouter(It.IsAny<DocumentEleve>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_le_type_document_appartient_a_un_autre_etablissement()
    {
        var documents = new Mock<IDocumentEleveRepository>();
        var eleves = new Mock<IEleveRepository>();
        var types = new Mock<ITypeDocumentRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(documents, eleves, types, uow, typeSysteme: false, typeAutreEtablissement: Guid.NewGuid());
        var commande = new CreerDocumentEleveCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), false, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        documents.Verify(r => r.Ajouter(It.IsAny<DocumentEleve>()), Times.Never);
    }
}
