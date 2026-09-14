using GenieSoft.Application.DocumentsGeneres.Queries.ObtenirDocumentsGeneres;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.DocumentsGeneres;

public class ObtenirDocumentsGeneresHandlerTests
{
    [Fact]
    public async Task Handle_retourne_tous_les_documents_sans_filtre()
    {
        var etablissementId = Guid.NewGuid();
        var document1 = new DocumentGenere(etablissementId, Guid.NewGuid(), "certificat_scolarite");
        var document2 = new DocumentGenere(etablissementId, Guid.NewGuid(), "attestation_reussite");
        var documents = new Mock<IDocumentGenereRepository>();
        documents.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { document1, document2 });
        var handler = new ObtenirDocumentsGeneresHandler(documents.Object);

        var resultat = await handler.Handle(new ObtenirDocumentsGeneresQuery(etablissementId, null), CancellationToken.None);

        Assert.Equal(2, resultat.Count);
    }

    [Fact]
    public async Task Handle_filtre_par_eleve_quand_precise()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var documentCible = new DocumentGenere(etablissementId, eleveId, "certificat_scolarite");
        var documentAutre = new DocumentGenere(etablissementId, Guid.NewGuid(), "attestation_reussite");
        var documents = new Mock<IDocumentGenereRepository>();
        documents.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { documentCible, documentAutre });
        var handler = new ObtenirDocumentsGeneresHandler(documents.Object);

        var resultat = await handler.Handle(new ObtenirDocumentsGeneresQuery(etablissementId, eleveId), CancellationToken.None);

        Assert.Single(resultat);
        Assert.Equal(documentCible.Id, resultat[0].Id);
    }
}
