using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Eleves.Commands.ChangerStatutEleve;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Eleves;

public class ChangerStatutEleveHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 6, 10, 0, 0, DateTimeKind.Utc);

    private static (ChangerStatutEleveHandler handler, Mock<IHistoriqueStatutEleveRepository> journal, Eleve eleve, Guid ancienStatutId, Guid nouveauStatutId)
        CreerHandler(bool eleveTrouve = true, bool nouveauStatutTrouve = true, bool nouveauStatutSysteme = true, Guid? nouveauStatutAutreEtablissement = null, bool nouveauStatutCompteCommeActif = true)
    {
        var eleves = new Mock<IEleveRepository>();
        var statuts = new Mock<IStatutEleveRepository>();
        var journal = new Mock<IHistoriqueStatutEleveRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);

        var ancienStatutId = Guid.NewGuid();
        var nouveauStatutId = Guid.NewGuid();
        var eleve = new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", DateTime.UtcNow, ancienStatutId);

        eleves.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve ? eleve : null);
        statuts.Setup(r => r.ObtenirParIdAsync(ancienStatutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEleve("INSCRIT", "Inscrit", true, null));
        statuts.Setup(r => r.ObtenirParIdAsync(nouveauStatutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(nouveauStatutTrouve
                ? new StatutEleve("SUSPENDU", "Suspendu", nouveauStatutSysteme, nouveauStatutSysteme ? null : (nouveauStatutAutreEtablissement ?? Guid.NewGuid()), nouveauStatutCompteCommeActif)
                : null);

        var handler = new ChangerStatutEleveHandler(eleves.Object, statuts.Object, journal.Object, horloge.Object, uow.Object);
        return (handler, journal, eleve, ancienStatutId, nouveauStatutId);
    }

    [Fact]
    public async Task Handle_change_le_statut_et_ecrit_lhistorique_avec_les_bonnes_valeurs()
    {
        var (handler, journal, eleve, _, nouveauStatutId) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var changePar = Guid.NewGuid();
        var commande = new ChangerStatutEleveCommand(etablissementId, eleveId, nouveauStatutId, changePar);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(nouveauStatutId, eleve.StatutEleveId);
        journal.Verify(r => r.Ajouter(It.Is<HistoriqueStatutEleve>(h =>
            h.AncienStatut == "INSCRIT" && h.NouveauStatut == "SUSPENDU" && h.ChangePar == changePar && h.DateCreation == Maintenant)), Times.Once);
    }

    /// <summary>Corrige un bug réel trouvé en revue (RAPPORT.md §39) : avant,
    /// ce handler ne touchait jamais Eleve.Actif, qui restait figé à true
    /// pour toujours quel que soit le nouveau statut.</summary>
    [Fact]
    public async Task Handle_desactive_leleve_si_le_nouveau_statut_ne_compte_pas_comme_actif()
    {
        var (handler, _, eleve, _, nouveauStatutId) = CreerHandler(nouveauStatutCompteCommeActif: false);
        var commande = new ChangerStatutEleveCommand(Guid.NewGuid(), Guid.NewGuid(), nouveauStatutId, Guid.NewGuid());

        Assert.True(eleve.Actif);
        await handler.Handle(commande, CancellationToken.None);

        Assert.False(eleve.Actif);
    }

    [Fact]
    public async Task Handle_refuse_si_leleve_est_introuvable()
    {
        var (handler, journal, _, _, nouveauStatutId) = CreerHandler(eleveTrouve: false);
        var commande = new ChangerStatutEleveCommand(Guid.NewGuid(), Guid.NewGuid(), nouveauStatutId, Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        journal.Verify(r => r.Ajouter(It.IsAny<HistoriqueStatutEleve>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_le_nouveau_statut_est_introuvable()
    {
        var (handler, journal, _, _, nouveauStatutId) = CreerHandler(nouveauStatutTrouve: false);
        var commande = new ChangerStatutEleveCommand(Guid.NewGuid(), Guid.NewGuid(), nouveauStatutId, Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        journal.Verify(r => r.Ajouter(It.IsAny<HistoriqueStatutEleve>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_le_nouveau_statut_appartient_a_un_autre_etablissement()
    {
        var (handler, journal, _, _, nouveauStatutId) = CreerHandler(nouveauStatutSysteme: false, nouveauStatutAutreEtablissement: Guid.NewGuid());
        var commande = new ChangerStatutEleveCommand(Guid.NewGuid(), Guid.NewGuid(), nouveauStatutId, Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        journal.Verify(r => r.Ajouter(It.IsAny<HistoriqueStatutEleve>()), Times.Never);
    }
}
