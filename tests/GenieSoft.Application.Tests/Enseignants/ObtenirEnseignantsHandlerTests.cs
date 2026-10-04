using GenieSoft.Application.Enseignants.Queries.ObtenirEnseignants;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Enseignants;

public class ObtenirEnseignantsHandlerTests
{
    [Fact]
    public async Task Handle_regroupe_les_matieres_enseignees_par_enseignant()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var enseignant1 = new Enseignant(etablissementId, "Amadou", "Ibrahim", statutId, email: "amadou@ecole.ne");
        var enseignant2 = new Enseignant(etablissementId, "Fatima", "Souley", statutId);
        var matiere1 = Guid.NewGuid();
        var matiere2 = Guid.NewGuid();

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([enseignant1, enseignant2]);
        var enseignantsMatieres = new Mock<IEnseignantMatiereRepository>();
        enseignantsMatieres.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new EnseignantMatiere(etablissementId, enseignant1.Id, matiere1),
                new EnseignantMatiere(etablissementId, enseignant1.Id, matiere2),
            ]);
        var handler = new ObtenirEnseignantsHandler(enseignants.Object, enseignantsMatieres.Object);

        var resultat = await handler.Handle(new ObtenirEnseignantsQuery(etablissementId), CancellationToken.None);

        var dto1 = Assert.Single(resultat, d => d.Id == enseignant1.Id);
        Assert.Equal("amadou@ecole.ne", dto1.Email);
        Assert.Equal(2, dto1.MatiereIds.Count);
        Assert.Contains(matiere1, dto1.MatiereIds);
        Assert.Contains(matiere2, dto1.MatiereIds);

        var dto2 = Assert.Single(resultat, d => d.Id == enseignant2.Id);
        Assert.Empty(dto2.MatiereIds);
    }
}
