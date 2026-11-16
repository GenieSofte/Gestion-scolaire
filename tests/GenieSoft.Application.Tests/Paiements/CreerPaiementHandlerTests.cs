using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Paiements.Commands.CreerPaiement;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Paiements;

public class CreerPaiementHandlerTests
{
    private readonly Guid _etablissementId = Guid.NewGuid();
    private readonly Guid _eleveId = Guid.NewGuid();
    private readonly Guid _modePaiementId = Guid.NewGuid();

    private (Mock<IPaiementRepository> paiements, Mock<IRecuRepository> recus, Mock<IEcheancierRepository> echeanciers,
        Mock<IEleveRepository> eleves, Mock<IModePaiementRepository> modesPaiement, Mock<ISyntheseFinanciereEleveRepository> syntheses,
        Mock<IJournalAuditRepository> journalAudit, Mock<IUnitOfWork> uow, CreerPaiementHandler handler, Echeancier echeancier) CreerHandler(decimal montantTotal = 50000m)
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
        var echeancier = new Echeancier(_etablissementId, _eleveId, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), montantTotal, null);
        var modePaiement = new ModePaiement("ESPECES", "Espèces", true, null);

        eleves.Setup(e => e.ObtenirParIdAsync(_eleveId, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(eleve);
        echeanciers.Setup(e => e.ObtenirParIdAsync(echeancier.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(echeancier);
        echeanciers.Setup(e => e.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Echeancier> { echeancier });
        modesPaiement.Setup(m => m.ObtenirParIdAsync(_modePaiementId, It.IsAny<CancellationToken>())).ReturnsAsync(modePaiement);
        recus.Setup(r => r.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Recu>());
        syntheses.Setup(s => s.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SyntheseFinanciereEleve>());

        var handler = new CreerPaiementHandler(paiements.Object, recus.Object, echeanciers.Object, eleves.Object, modesPaiement.Object, syntheses.Object, journalAudit.Object, uow.Object);
        return (paiements, recus, echeanciers, eleves, modesPaiement, syntheses, journalAudit, uow, handler, echeancier);
    }

    [Fact]
    public async Task Handle_cree_le_paiement_le_recu_et_met_a_jour_lecheancier()
    {
        var (paiements, recus, echeanciers, _, _, syntheses, journalAudit, uow, handler, echeancier) = CreerHandler();
        var enregistrePar = Guid.NewGuid();
        var commande = new CreerPaiementCommand(_etablissementId, _eleveId, echeancier.Id, 20000m, DateTime.UtcNow, _modePaiementId, "TXN-1", "REC-0001", "Frais de scolarité", enregistrePar);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        paiements.Verify(p => p.Ajouter(It.Is<Paiement>(pa => pa.Id == id && pa.Montant == 20000m && pa.RecuId != null)), Times.Once);
        recus.Verify(r => r.Ajouter(It.Is<Recu>(re => re.NumeroRecu == "REC-0001" && re.PaiementId == id)), Times.Once);
        Assert.Equal(20000m, echeancier.MontantPaye);
        Assert.Equal(30000m, echeancier.Solde);
        syntheses.Verify(s => s.Ajouter(It.Is<SyntheseFinanciereEleve>(sy => sy.TotalPaye == 20000m && sy.StatutPaiement == StatutPaiementEleve.Partiel)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == enregistrePar
            && a.Module == GenieSoft.Domain.Common.ModulesAudit.Paiement
            && a.Action == GenieSoft.Domain.Common.ActionsAudit.Creation
            && a.TypeEntite == nameof(Paiement)
            && a.EntiteId == id
            && EstJsonValide(a.NouvellesValeurs)
            && a.NouvellesValeurs!.Contains("20000")
            && a.NouvellesValeurs!.Contains(_eleveId.ToString())
            && a.NouvellesValeurs!.Contains(echeancier.Id.ToString()))), Times.Once);
    }

    private static bool EstJsonValide(string? json)
    {
        if (json is null) return false;
        try
        {
            JsonDocument.Parse(json);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    [Fact]
    public async Task Handle_sans_EnregistrePar_ne_journalise_rien_mais_cree_quand_meme_le_paiement()
    {
        var (paiements, _, _, _, _, _, journalAudit, _, handler, echeancier) = CreerHandler();
        var commande = new CreerPaiementCommand(_etablissementId, _eleveId, echeancier.Id, 20000m, DateTime.UtcNow, _modePaiementId, null, "REC-0006", null, null);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        paiements.Verify(p => p.Ajouter(It.IsAny<Paiement>()), Times.Once);
        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_met_a_jour_une_synthese_existante_au_lieu_den_creer_une_nouvelle()
    {
        var (_, _, _, _, _, syntheses, _, _, handler, echeancier) = CreerHandler();
        var syntheseExistante = new SyntheseFinanciereEleve(_etablissementId, _eleveId, 50000m, 0m, 50000m, StatutPaiementEleve.AJour);
        syntheses.Setup(s => s.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SyntheseFinanciereEleve> { syntheseExistante });

        var commande = new CreerPaiementCommand(_etablissementId, _eleveId, echeancier.Id, 50000m, DateTime.UtcNow, _modePaiementId, null, "REC-0002", null, null);
        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(50000m, syntheseExistante.TotalPaye);
        Assert.Equal(0m, syntheseExistante.SoldeRestant);
        Assert.Equal(StatutPaiementEleve.Solde, syntheseExistante.StatutPaiement);
        syntheses.Verify(s => s.Ajouter(It.IsAny<SyntheseFinanciereEleve>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_surpaiement_et_ne_persiste_rien()
    {
        var (paiements, recus, _, _, _, syntheses, _, uow, handler, echeancier) = CreerHandler(montantTotal: 10000m);
        var commande = new CreerPaiementCommand(_etablissementId, _eleveId, echeancier.Id, 10001m, DateTime.UtcNow, _modePaiementId, null, "REC-0003", null, null);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));

        Assert.Equal(0m, echeancier.MontantPaye);
        paiements.Verify(p => p.Ajouter(It.IsAny<Paiement>()), Times.Never);
        recus.Verify(r => r.Ajouter(It.IsAny<Recu>()), Times.Never);
        syntheses.Verify(s => s.Ajouter(It.IsAny<SyntheseFinanciereEleve>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_echeancier_dun_autre_eleve()
    {
        var (_, _, echeanciers, eleves, modesPaiement, _, _, _, handler, _) = CreerHandler();
        var autreEleveId = Guid.NewGuid();
        var echeancierAutreEleve = new Echeancier(_etablissementId, autreEleveId, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, null);
        echeanciers.Setup(e => e.ObtenirParIdAsync(echeancierAutreEleve.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(echeancierAutreEleve);
        eleves.Setup(e => e.ObtenirParIdAsync(_eleveId, _etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(_etablissementId, "MAT-003", "Ali", "Moussa", new DateTime(2011, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));

        var commande = new CreerPaiementCommand(_etablissementId, _eleveId, echeancierAutreEleve.Id, 1000m, DateTime.UtcNow, _modePaiementId, null, "REC-0004", null, null);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_echeancier_introuvable()
    {
        var (_, _, _, _, _, _, _, _, handler, _) = CreerHandler();
        var commande = new CreerPaiementCommand(_etablissementId, _eleveId, Guid.NewGuid(), 1000m, DateTime.UtcNow, _modePaiementId, null, "REC-0005", null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    /// <summary>Audit équipe pluridisciplinaire dédié à "Enregistrer un paiement" (RAPPORT.md) :
    /// un mode de paiement archivé ne doit plus pouvoir être utilisé pour un nouveau paiement —
    /// les paiements déjà existants qui le référencent ne sont pas affectés.</summary>
    [Fact]
    public async Task Handle_refuse_un_mode_de_paiement_archive()
    {
        var (_, _, _, _, modesPaiement, _, _, _, handler, echeancier) = CreerHandler();
        var modeArchive = new ModePaiement("CHEQUE", "Chèque", false, _etablissementId);
        modeArchive.MarquerSupprime(null, DateTime.UtcNow);
        modesPaiement.Setup(m => m.ObtenirParIdAsync(_modePaiementId, It.IsAny<CancellationToken>())).ReturnsAsync(modeArchive);

        var commande = new CreerPaiementCommand(_etablissementId, _eleveId, echeancier.Id, 1000m, DateTime.UtcNow, _modePaiementId, null, "REC-0007", null, null);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    /// <summary>Jusqu'ici, seul l'index unique (etablissement_id, numero_recu) protégeait contre un
    /// doublon, et une violation atterrissait dans le gestionnaire d'erreurs générique. Vérifié ici
    /// AVANT l'insertion, avec un message précis.</summary>
    [Fact]
    public async Task Handle_refuse_un_numero_de_recu_deja_utilise()
    {
        var (_, recus, _, _, _, _, _, uow, handler, echeancier) = CreerHandler();
        var recuExistant = new Recu(_etablissementId, "REC-0008", _eleveId, null, 1000m, null, DateTime.UtcNow, null);
        recus.Setup(r => r.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Recu> { recuExistant });

        var commande = new CreerPaiementCommand(_etablissementId, _eleveId, echeancier.Id, 1000m, DateTime.UtcNow, _modePaiementId, null, " rec-0008 ", null, null);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
