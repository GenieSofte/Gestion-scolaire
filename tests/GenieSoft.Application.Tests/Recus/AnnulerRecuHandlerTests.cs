using GenieSoft.Application.Recus.Commands.AnnulerRecu;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Recus;

public class AnnulerRecuHandlerTests
{
    private readonly Guid _etablissementId = Guid.NewGuid();
    private readonly Guid _eleveId = Guid.NewGuid();

    private (Mock<IRecuRepository> recus, Mock<IPaiementRepository> paiements, Mock<IEcheancierRepository> echeanciers,
        Mock<ISyntheseFinanciereEleveRepository> syntheses, Mock<IJournalAuditRepository> journalAudit, Mock<IUnitOfWork> uow, AnnulerRecuHandler handler,
        Recu recu, Paiement paiement, Echeancier echeancier) CreerScenario()
    {
        var recus = new Mock<IRecuRepository>();
        var paiements = new Mock<IPaiementRepository>();
        var echeanciers = new Mock<IEcheancierRepository>();
        var syntheses = new Mock<ISyntheseFinanciereEleveRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        var echeancier = new Echeancier(_etablissementId, _eleveId, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        echeancier.AppliquerPaiement(20000m, DateTime.UtcNow);
        var paiement = new Paiement(_etablissementId, _eleveId, echeancier.Id, 20000m, DateTime.UtcNow, Guid.NewGuid(), null, null);
        var recu = new Recu(_etablissementId, "REC-0001", _eleveId, paiement.Id, 20000m, null, DateTime.UtcNow, null);

        recus.Setup(r => r.ObtenirParIdAsync(recu.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(recu);
        paiements.Setup(p => p.ObtenirParIdAsync(paiement.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(paiement);
        echeanciers.Setup(e => e.ObtenirParIdAsync(echeancier.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(echeancier);
        echeanciers.Setup(e => e.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Echeancier> { echeancier });

        var synthese = new SyntheseFinanciereEleve(_etablissementId, _eleveId, 50000m, 20000m, 30000m, StatutPaiementEleve.Partiel);
        syntheses.Setup(s => s.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SyntheseFinanciereEleve> { synthese });

        var handler = new AnnulerRecuHandler(recus.Object, paiements.Object, echeanciers.Object, syntheses.Object, journalAudit.Object, uow.Object);
        return (recus, paiements, echeanciers, syntheses, journalAudit, uow, handler, recu, paiement, echeancier);
    }

    [Fact]
    public async Task Handle_annule_le_recu_et_reintegre_leffet_sur_lecheancier_et_la_synthese()
    {
        var (_, _, _, syntheses, journalAudit, uow, handler, recu, _, echeancier) = CreerScenario();
        var utilisateurId = Guid.NewGuid();

        await handler.Handle(new AnnulerRecuCommand(_etablissementId, recu.Id, "Erreur de saisie", utilisateurId), CancellationToken.None);

        Assert.True(recu.Annule);
        Assert.Equal("Erreur de saisie", recu.MotifAnnulation);
        Assert.Equal(0m, echeancier.MontantPaye);
        Assert.Equal(50000m, echeancier.Solde);
        var synthese = (await syntheses.Object.ObtenirTousAsync(_etablissementId, CancellationToken.None)).Single();
        Assert.Equal(0m, synthese.TotalPaye);
        Assert.Equal(StatutPaiementEleve.AJour, synthese.StatutPaiement);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == utilisateurId
            && a.Module == ModulesAudit.Recu
            && a.Action == ActionsAudit.Annulation
            && a.TypeEntite == nameof(Recu)
            && a.EntiteId == recu.Id
            && a.NouvellesValeurs!.Contains("Erreur de saisie"))), Times.Once);
    }

    [Fact]
    public async Task Handle_sans_utilisateur_ne_journalise_rien_mais_annule_quand_meme()
    {
        var (_, _, _, _, journalAudit, _, handler, recu, _, _) = CreerScenario();

        await handler.Handle(new AnnulerRecuCommand(_etablissementId, recu.Id, "Erreur de saisie"), CancellationToken.None);

        Assert.True(recu.Annule);
        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_dannuler_un_recu_deja_annule()
    {
        var (_, _, _, _, _, _, handler, recu, _, _) = CreerScenario();
        recu.Annuler("Première annulation", DateTime.UtcNow);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new AnnulerRecuCommand(_etablissementId, recu.Id, "Deuxième tentative"), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_recu_introuvable()
    {
        var (recus, _, _, _, _, _, handler, _, _, _) = CreerScenario();
        recus.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Recu?)null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(new AnnulerRecuCommand(_etablissementId, Guid.NewGuid(), "Motif"), CancellationToken.None));
    }
}
