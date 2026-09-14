using GenieSoft.Application.TypesDocument.Commands.CreerTypeDocument;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.TypesDocument;

public class CreerTypeDocumentHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_type_document_et_retourne_son_identifiant()
    {
        var types = new Mock<ITypeDocumentRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerTypeDocumentHandler(types.Object, uow.Object);
        var commande = new CreerTypeDocumentCommand("Acte de naissance", true, false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        types.Verify(r => r.Ajouter(It.IsAny<TypeDocument>()), Times.Once);
    }
}
