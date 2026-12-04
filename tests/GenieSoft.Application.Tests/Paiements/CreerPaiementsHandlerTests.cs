using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Paiements.Commands.CreerPaiements;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Paiements;

public class CreerPaiementsHandlerTests
{
    private readonly Guid _etablissementId = Guid.NewGuid();
    private readonly Guid _eleveId = Guid.NewGuid();
    private readonly Guid _modePaiementId = Guid.NewGuid();

    private (Mock<IPaiementRepository> paiements, Mock<IRecuRepository> recus, Mock<IEcheancierRepository> echeanciers,
        Mock<IEleveRepository> eleves, Mock<IModePaiementRepository> modesPaiement, Mock<ISyntheseFinanciereEleveRepository> syntheses,
        Mock<IJournalAuditRepository> journalAudit, Mock<IUnitOfWork> uow, CreerPaiementsHandler handler, Echeancier echeancier1, Echeancier echeancier2) CreerHandler()
    {
        var paiements = new Mock<IPaiementRepository>();
        var recus = new Mock<IRecuRepository>();
        var echeanciers = new Mock<IEcheancierRepository>();
        var eleves = new Mock<IEleveRepository>();
        var modesPaiement = new Mock<IModePaiementRepository>();
        var syntheses = new Mock<ISyntheseFinanciereEleveRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        var eleve = new Eleve(_etablissementId, "MAT-001", "Amina", "Souley", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid());
        var echeancier1 = new Echeancier(_etablissementId, _eleveId, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        var echeancier2 = new Echeancier(_etablissementId, _eleveId, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 30000m, null);
        var modePaiement = new ModePaiement("ESPECES", "Espèces", true, null);

        eleves.Setup(e => e.ObtenirParIdAsync(_eleveId, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(eleve);
        echeanciers.Setup(e => e.ObtenirParIdAsync(echeancier1.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(echeancier1);
        echeanciers.Setup(e => e.ObtenirParIdAsync(echeancier2.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(echeancier2);
        echeanciers.Setup(e => e.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Echeancier> { echeancier1, echeancier2 });
        modesPaiement.Setup(m => m.ObtenirParIdAsync(_modePaiementId, It.IsAny<CancellationToken>())).ReturnsAsync(modePaiement);
        recus.Setup(r => r.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Recu>());
        syntheses.Setup(s => s.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SyntheseFinanciereEleve>());

        var handler = new CreerPaiementsHandler(paiements.Object, recus.Object, echeanciers.Object, eleves.Object, modesPaiement.Object, syntheses.Object, journalAudit.Object, uow.Object);
        return (paiements, recus, echeanciers, eleves, modesPaiement, syntheses, journalAudit, uow, handler, echeancier1, echeancier2);
    }

    [Fact]
    public async Task Handle_cree_un_paiement_par_echeancier_un_seul_recu_et_recalcule_la_synthese_une_seule_fois()
    {
        var (paiements, recus, _, _, _, syntheses, journalAudit, uow, handler, echeancier1, echeancier2) = CreerHandler();
        var enregistrePar = Guid.NewGuid();
        var commande = new CreerPaiementsCommand(
            _etablissementId, _eleveId, _modePaiementId, DateTime.UtcNow,
            [new PaiementLigneItem(echeancier1.Id, 20000m, "REC-0001"), new PaiementLigneItem(echeancier2.Id, 30000m, "REC-0002")],
            enregistrePar);

        var ids = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(2, ids.Count);
        paiements.Verify(p => p.Ajouter(It.IsAny<Paiement>()), Times.Exactly(2));
        // Travail 16 : un seul reçu, au numéro de la première ligne, dont le total est la somme des lignes.
        recus.Verify(r => r.Ajouter(It.Is<Recu>(x => x.NumeroRecu == "REC-0001" && x.Montant == 50000m)), Times.Once);
        recus.Verify(r => r.Ajouter(It.IsAny<Recu>()), Times.Once);
        Assert.Equal(20000m, echeancier1.MontantPaye);
        Assert.Equal(30000m, echeancier2.MontantPaye);
        // TotalDu = 50000 (échéancier1) + 30000 (échéancier2) = 80000 ; TotalPaye = 20000 + 30000 = 50000 < 80000 → Partiel.
        syntheses.Verify(s => s.Ajouter(It.Is<SyntheseFinanciereEleve>(sy => sy.TotalPaye == 50000m && sy.StatutPaiement == StatutPaiementEleve.Partiel)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == enregistrePar
            && a.Module == GenieSoft.Domain.Common.ModulesAudit.Paiement
            && a.Action == GenieSoft.Domain.Common.ActionsAudit.Creation
            && a.TypeEntite == nameof(Paiement)
            && a.NouvellesValeurs!.Contains("50000"))), Times.Once);
    }

    [Fact]
    public async Task Handle_sans_EnregistrePar_ne_journalise_rien()
    {
        var (_, _, _, _, _, _, journalAudit, _, handler, echeancier1, _) = CreerHandler();
        var commande = new CreerPaiementsCommand(
            _etablissementId, _eleveId, _modePaiementId, DateTime.UtcNow,
            [new PaiementLigneItem(echeancier1.Id, 20000m, "REC-0003")]);

        await handler.Handle(commande, CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    /// <summary>Point 13.1 — tout ou rien : un surpaiement sur la SECONDE ligne doit annuler
    /// TOUT le lot, y compris la première ligne pourtant valide isolément.</summary>
    [Fact]
    public async Task Handle_annule_tout_le_lot_si_une_seule_ligne_est_un_surpaiement()
    {
        var (paiements, recus, _, _, _, syntheses, _, uow, handler, echeancier1, echeancier2) = CreerHandler();
        var commande = new CreerPaiementsCommand(
            _etablissementId, _eleveId, _modePaiementId, DateTime.UtcNow,
            [new PaiementLigneItem(echeancier1.Id, 20000m, "REC-0004"), new PaiementLigneItem(echeancier2.Id, 30001m, "REC-0005")]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));

        Assert.Equal(0m, echeancier1.MontantPaye);
        Assert.Equal(0m, echeancier2.MontantPaye);
        paiements.Verify(p => p.Ajouter(It.IsAny<Paiement>()), Times.Never);
        recus.Verify(r => r.Ajouter(It.IsAny<Recu>()), Times.Never);
        syntheses.Verify(s => s.Ajouter(It.IsAny<SyntheseFinanciereEleve>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_une_meme_echeance_deux_fois_dans_le_lot()
    {
        var (paiements, _, _, _, _, _, _, _, handler, echeancier1, _) = CreerHandler();
        var commande = new CreerPaiementsCommand(
            _etablissementId, _eleveId, _modePaiementId, DateTime.UtcNow,
            [new PaiementLigneItem(echeancier1.Id, 10000m, "REC-X"), new PaiementLigneItem(echeancier1.Id, 10000m, "REC-X")]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        paiements.Verify(p => p.Ajouter(It.IsAny<Paiement>()), Times.Never);
    }

    /// <summary>Travail 16 : chaque paiement du lot pointe vers le même reçu ; un lot d'une seule ligne donne 1 reçu, 1 ligne.</summary>
    [Fact]
    public async Task Handle_relie_toutes_les_lignes_au_meme_recu()
    {
        var (paiements, recus, _, _, _, _, _, _, handler, echeancier1, echeancier2) = CreerHandler();
        var ajoutes = new List<Paiement>();
        Recu? recu = null;
        paiements.Setup(p => p.Ajouter(It.IsAny<Paiement>())).Callback<Paiement>(ajoutes.Add);
        recus.Setup(r => r.Ajouter(It.IsAny<Recu>())).Callback<Recu>(r => recu = r);

        await handler.Handle(new CreerPaiementsCommand(_etablissementId, _eleveId, _modePaiementId, DateTime.UtcNow,
            [new PaiementLigneItem(echeancier1.Id, 15000m, "REC-UN"), new PaiementLigneItem(echeancier2.Id, 5000m, "REC-UN")]), CancellationToken.None);

        Assert.NotNull(recu);
        Assert.Equal(2, ajoutes.Count);
        Assert.All(ajoutes, p => Assert.Equal(recu!.Id, p.RecuId));
        Assert.Equal(ajoutes.Sum(p => p.Montant), recu!.Montant);
    }

    [Fact]
    public async Task Handle_refuse_un_numero_de_recu_deja_utilise_en_base()
    {
        var (_, recus, _, _, _, _, _, uow, handler, echeancier1, _) = CreerHandler();
        var recuExistant = new Recu(_etablissementId, "REC-EXISTANT", _eleveId, null, 1000m, null, DateTime.UtcNow, null);
        recus.Setup(r => r.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Recu> { recuExistant });

        var commande = new CreerPaiementsCommand(
            _etablissementId, _eleveId, _modePaiementId, DateTime.UtcNow,
            [new PaiementLigneItem(echeancier1.Id, 1000m, " rec-existant ")]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_un_echeancier_appartient_a_un_autre_eleve()
    {
        var (_, _, echeanciers, _, _, _, _, _, handler, echeancier1, _) = CreerHandler();
        var echeancierAutreEleve = new Echeancier(_etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, null);
        echeanciers.Setup(e => e.ObtenirParIdAsync(echeancierAutreEleve.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(echeancierAutreEleve);

        var commande = new CreerPaiementsCommand(
            _etablissementId, _eleveId, _modePaiementId, DateTime.UtcNow,
            [new PaiementLigneItem(echeancier1.Id, 1000m, "REC-0010"), new PaiementLigneItem(echeancierAutreEleve.Id, 1000m, "REC-0011")]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_eleve_introuvable()
    {
        var (_, _, _, eleves, _, _, _, _, handler, echeancier1, _) = CreerHandler();
        eleves.Setup(e => e.ObtenirParIdAsync(_eleveId, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Eleve?)null);

        var commande = new CreerPaiementsCommand(
            _etablissementId, _eleveId, _modePaiementId, DateTime.UtcNow,
            [new PaiementLigneItem(echeancier1.Id, 1000m, "REC-0012")]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
