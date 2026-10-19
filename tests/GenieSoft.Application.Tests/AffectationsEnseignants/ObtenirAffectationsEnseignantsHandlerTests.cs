using GenieSoft.Application.AffectationsEnseignants.Queries.ObtenirAffectationsEnseignants;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.AffectationsEnseignants;

/// <summary>Point 7.3 de l'audit (PLAN/RECOMMANDATIONS.md, 2026-10-19, bug « changer
/// l'enseignant/la matière d'une classe n'est pas pris en compte ») : une affectation
/// archivée (ancien titulaire remplacé) ne doit plus jamais être renvoyée — sans ce
/// filtre, ClassesListeViewModel.ChargerClassesAsync pouvait retenir arbitrairement
/// l'ancienne OU la nouvelle affectation ProfesseurPrincipal=true (.GroupBy(...).First(),
/// ordre non garanti).</summary>
public class ObtenirAffectationsEnseignantsHandlerTests
{
    [Fact]
    public async Task Handle_exclut_les_affectations_archivees()
    {
        var etablissementId = Guid.NewGuid();
        var affectationActive = new AffectationEnseignant(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var affectationArchivee = new AffectationEnseignant(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        affectationArchivee.MarquerSupprime(null, DateTime.UtcNow);

        var affectations = new Mock<IAffectationEnseignantRepository>();
        affectations.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([affectationActive, affectationArchivee]);
        var handler = new ObtenirAffectationsEnseignantsHandler(affectations.Object);

        var resultat = await handler.Handle(new ObtenirAffectationsEnseignantsQuery(etablissementId), CancellationToken.None);

        var seule = Assert.Single(resultat);
        Assert.Equal(affectationActive.Id, seule.Id);
    }
}
