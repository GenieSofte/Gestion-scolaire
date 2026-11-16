using GenieSoft.Application.Echeanciers.Commands.CreerEcheancier;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Echeanciers;

public class CreerEcheancierHandlerTests
{
    private static (Mock<IEcheancierRepository> echeanciers, Mock<IEleveRepository> eleves, Mock<ITypeFraisRepository> typesFrais, Mock<IPeriodeFraisRepository> periodesFrais, Mock<IUnitOfWork> uow, CreerEcheancierHandler handler) CreerHandler()
    {
        var echeanciers = new Mock<IEcheancierRepository>();
        var eleves = new Mock<IEleveRepository>();
        var typesFrais = new Mock<ITypeFraisRepository>();
        var periodesFrais = new Mock<IPeriodeFraisRepository>();
        var uow = new Mock<IUnitOfWork>();
        // Par défaut, aucun échéancier existant — chaque test du doublon (ci-dessous) surcharge
        // explicitement ce setup pour simuler une combinaison élève × type × période déjà prise.
        echeanciers.Setup(r => r.ObtenirTousAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        // Année active (§153) : même Id que celle des échéanciers existants des tests de doublon.
        var annee = new AnneeScolaire(Guid.NewGuid(), "2026-2027", DateTime.UtcNow.AddMonths(-2), DateTime.UtcNow.AddMonths(8));
        typeof(GenieSoft.Domain.Common.EntiteBase).GetProperty("Id")!.SetValue(annee, Guid.Parse("20262027-0000-0000-0000-000000000001"));
        var annees = new Mock<IAnneeScolaireRepository>();
        annees.Setup(r => r.ObtenirToutesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([annee]);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new CreerEcheancierHandler(echeanciers.Object, eleves.Object, typesFrais.Object, periodesFrais.Object, uow.Object, annees.Object, horloge.Object);
        return (echeanciers, eleves, typesFrais, periodesFrais, uow, handler);
    }

    [Fact]
    public async Task Handle_cree_un_echeancier_quand_toutes_les_references_sont_valides()
    {
        var (echeanciers, eleves, typesFrais, periodesFrais, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periodeFraisId = Guid.NewGuid();

        eleves.Setup(e => e.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-001", "Amina", "Souley", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        typesFrais.Setup(t => t.ObtenirParIdAsync(typeFraisId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFrais("Scolarité", null, true, true, null, true, null));
        periodesFrais.Setup(p => p.ObtenirParIdAsync(periodeFraisId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PeriodeFrais("ANNUEL", "Annuel", true, null));

        var commande = new CreerEcheancierCommand(etablissementId, eleveId, typeFraisId, periodeFraisId, 50000m, null);
        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        echeanciers.Verify(r => r.Ajouter(It.Is<Echeancier>(e => e.Id == id && e.MontantTotal == 50000m)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_eleve_introuvable()
    {
        var (_, eleves, typesFrais, periodesFrais, _, handler) = CreerHandler();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Eleve?)null);

        var commande = new CreerEcheancierCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_type_frais_dun_autre_etablissement()
    {
        var (_, eleves, typesFrais, periodesFrais, _, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-002", "Ali", "Moussa", new DateTime(2011, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        typesFrais.Setup(t => t.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFrais("Cantine", null, false, false, null, false, Guid.NewGuid()));

        var commande = new CreerEcheancierCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    /// <summary>Audit équipe pluridisciplinaire dédié à "Assigner des frais" (RAPPORT.md) : un
    /// type de frais archivé ne doit plus pouvoir être utilisé pour créer un nouvel échéancier —
    /// les échéanciers déjà existants qui le référencent ne sont pas affectés.</summary>
    [Fact]
    public async Task Handle_refuse_un_type_de_frais_archive()
    {
        var (_, eleves, typesFrais, periodesFrais, _, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-003", "Halima", "Issoufou", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        var typeFraisArchive = new TypeFrais("Cantine", null, false, false, null, false, etablissementId);
        typeFraisArchive.MarquerSupprime(null, DateTime.UtcNow);
        typesFrais.Setup(t => t.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(typeFraisArchive);

        var commande = new CreerEcheancierCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, null);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    /// <summary>Second audit du même jour (retour utilisateur direct) : une réduction (bourse,
    /// remise familiale…) saisie dans "Assigner des frais" doit créer l'échéancier avec un solde
    /// déjà net, et conserver le montant brut + le motif pour la traçabilité.</summary>
    [Fact]
    public async Task Handle_cree_un_echeancier_avec_reduction_et_solde_net()
    {
        var (echeanciers, eleves, typesFrais, periodesFrais, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-004", "Zeinab", "Garba", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        typesFrais.Setup(t => t.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFrais("Scolarité", null, true, true, null, true, null));
        periodesFrais.Setup(p => p.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PeriodeFrais("ANNUEL", "Annuel", true, null));

        var commande = new CreerEcheancierCommand(
            etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50000m, null, 10000m, "Bourse au mérite");
        var id = await handler.Handle(commande, CancellationToken.None);

        echeanciers.Verify(r => r.Ajouter(It.Is<Echeancier>(e =>
            e.Id == id && e.MontantTotal == 50000m && e.MontantReduction == 10000m && e.MotifReduction == "Bourse au mérite" && e.Solde == 40000m)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Bug réel signalé le 2026-10-12 : rien n'empêchait d'assigner le même type de frais
    /// pour la même période à un élève plusieurs fois, chaque échéancier restant payable
    /// indépendamment jusqu'à son propre montant — dépassant ainsi silencieusement le tarif défini
    /// par la grille pour cette période. Désormais refusé ; "Modifier" (ModifierEcheancierHandler)
    /// est le chemin prévu pour corriger un échéancier existant non payé.</summary>
    [Fact]
    public async Task Handle_refuse_un_2e_echeancier_pour_le_meme_eleve_type_et_periode()
    {
        var (echeanciers, eleves, typesFrais, periodesFrais, _, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periodeFraisId = Guid.NewGuid();

        eleves.Setup(e => e.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-005", "Rabi", "Sani", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        typesFrais.Setup(t => t.ObtenirParIdAsync(typeFraisId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFrais("Scolarité", null, true, true, null, true, null));
        periodesFrais.Setup(p => p.ObtenirParIdAsync(periodeFraisId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PeriodeFrais("TRIMESTRE_1", "Trimestre 1", true, null));

        var existant = new Echeancier(etablissementId, eleveId, typeFraisId, periodeFraisId, Guid.Parse("20262027-0000-0000-0000-000000000001"), 30000m, null);
        echeanciers.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([existant]);

        var commande = new CreerEcheancierCommand(etablissementId, eleveId, typeFraisId, periodeFraisId, 20000m, null);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        echeanciers.Verify(r => r.Ajouter(It.IsAny<Echeancier>()), Times.Never);
    }

    /// <summary>Contrôle que le refus ci-dessus cible bien la combinaison précise, pas tout
    /// échéancier existant de l'élève : une période différente pour le même élève × type reste
    /// autorisée (ex. Trimestre 2 après Trimestre 1).</summary>
    [Fact]
    public async Task Handle_autorise_le_meme_eleve_et_type_pour_une_periode_differente()
    {
        var (echeanciers, eleves, typesFrais, periodesFrais, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periodeFraisExistante = Guid.NewGuid();
        var periodeFraisNouvelle = Guid.NewGuid();

        eleves.Setup(e => e.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-006", "Oumar", "Ibrahim", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        typesFrais.Setup(t => t.ObtenirParIdAsync(typeFraisId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFrais("Scolarité", null, true, true, null, true, null));
        periodesFrais.Setup(p => p.ObtenirParIdAsync(periodeFraisNouvelle, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PeriodeFrais("TRIMESTRE_2", "Trimestre 2", true, null));

        var existant = new Echeancier(etablissementId, eleveId, typeFraisId, periodeFraisExistante, Guid.Parse("20262027-0000-0000-0000-000000000001"), 30000m, null);
        echeanciers.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([existant]);

        var commande = new CreerEcheancierCommand(etablissementId, eleveId, typeFraisId, periodeFraisNouvelle, 20000m, null);
        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        echeanciers.Verify(r => r.Ajouter(It.IsAny<Echeancier>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
