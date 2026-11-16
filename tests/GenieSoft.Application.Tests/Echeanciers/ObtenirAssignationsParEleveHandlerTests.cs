using GenieSoft.Application.Echeanciers.Queries.ObtenirAssignationsParEleve;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Echeanciers;

public class ObtenirAssignationsParEleveHandlerTests
{
    /// <summary>Point 13.2 de l'audit — un élève actif sans aucun échéancier doit
    /// apparaître avec NombreAssignations=0, pas être absent du résultat (bug de
    /// FinancesViewModel.RafraichirLignes que cette nouvelle requête corrige).</summary>
    [Fact]
    public async Task Handle_inclut_un_eleve_actif_sans_aucun_echeancier_avec_zero_assignation()
    {
        var etablissementId = Guid.NewGuid();
        var eleveSansEcheancier = new Eleve(etablissementId, "MAT-001", "Amina", "Souley", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid());
        var eleveAvecEcheancier = new Eleve(etablissementId, "MAT-002", "Ali", "Moussa", new DateTime(2011, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid());

        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(e => e.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Eleve> { eleveSansEcheancier, eleveAvecEcheancier });

        var echeancier1 = new Echeancier(etablissementId, eleveAvecEcheancier.Id, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, null);
        var echeancier2 = new Echeancier(etablissementId, eleveAvecEcheancier.Id, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, null);
        var echeanciers = new Mock<IEcheancierRepository>();
        echeanciers.Setup(e => e.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Echeancier> { echeancier1, echeancier2 });

        var handler = new ObtenirAssignationsParEleveHandler(eleves.Object, echeanciers.Object);

        var resultat = await handler.Handle(new ObtenirAssignationsParEleveQuery(etablissementId), CancellationToken.None);

        Assert.Equal(2, resultat.Count);
        Assert.Equal(0, resultat.Single(r => r.EleveId == eleveSansEcheancier.Id).NombreAssignations);
        Assert.Equal(2, resultat.Single(r => r.EleveId == eleveAvecEcheancier.Id).NombreAssignations);
    }

    [Fact]
    public async Task Handle_exclut_un_eleve_inactif()
    {
        var etablissementId = Guid.NewGuid();
        var eleveInactif = new Eleve(etablissementId, "MAT-003", "Halima", "Issoufou", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid());
        eleveInactif.ChangerStatut(Guid.NewGuid(), false, DateTime.UtcNow);

        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(e => e.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Eleve> { eleveInactif });

        var echeanciers = new Mock<IEcheancierRepository>();
        echeanciers.Setup(e => e.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Echeancier>());

        var handler = new ObtenirAssignationsParEleveHandler(eleves.Object, echeanciers.Object);

        var resultat = await handler.Handle(new ObtenirAssignationsParEleveQuery(etablissementId), CancellationToken.None);

        Assert.Empty(resultat);
    }
}
