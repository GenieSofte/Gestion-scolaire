using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>RAPPORT.md §153 : année scolaire des échéanciers poussés (ancien poste complété) et doublons par année rejoués au push.</summary>
public class EcheanciersSynchronisationTests
{
    private static readonly Guid Ecole = Guid.NewGuid(), Eleve = Guid.NewGuid(), Type = Guid.NewGuid(), Periode = Guid.NewGuid();
    private static readonly AnneeScolaire Active = new(Ecole, "2026-2027", DateTime.UtcNow.AddMonths(-2), DateTime.UtcNow.AddMonths(8));
    private static readonly AnneeScolaire Precedente = new(Ecole, "2025-2026", DateTime.UtcNow.AddMonths(-14), DateTime.UtcNow.AddMonths(-4));

    private static (PousserChangementsHandler Handler, List<EntiteBase> Ajoutees) Handler(IReadOnlyList<Echeancier> existants)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var ajoutees = new List<EntiteBase>();
        registre.Setup(r => r.Ajouter(It.IsAny<EntiteBase>())).Callback<EntiteBase>(ajoutees.Add);
        var annees = new Mock<IAnneeScolaireRepository>();
        annees.Setup(a => a.ObtenirToutesAsync(Ecole, It.IsAny<CancellationToken>())).ReturnsAsync([Precedente, Active]);
        var echeanciers = new Mock<IEcheancierRepository>();
        echeanciers.Setup(e => e.ObtenirParEleveAsync(Eleve, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync(existants);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            anneesScolaires: annees.Object, echeanciers: echeanciers.Object);
        return (handler, ajoutees);
    }

    private static ChangementEntrantDto Creation(Guid? annee)
    {
        var valeurs = new Dictionary<string, object?>
        {
            [nameof(Echeancier.EleveId)] = Eleve, [nameof(Echeancier.TypeFraisId)] = Type, [nameof(Echeancier.PeriodeFraisId)] = Periode,
            [nameof(Echeancier.MontantTotal)] = 1000m, [nameof(Echeancier.Solde)] = 1000m,
        };
        if (annee is not null) valeurs[nameof(Echeancier.AnneeScolaireId)] = annee;
        return new(Guid.NewGuid(), "echeancier", Guid.NewGuid(), "Creation",
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));
    }

    private static async Task<ResultatChangementDto> Pousser(PousserChangementsHandler handler, ChangementEntrantDto changement) =>
        Assert.Single(await handler.Handle(
            new PousserChangementsCommand(Ecole, Guid.NewGuid(), [changement], Permissions: ["echeancier.creer"], VersionProtocole: 2), CancellationToken.None));

    [Fact]
    public async Task Un_ancien_poste_sans_annee_est_accepte_et_complete_avec_l_annee_active()
    {
        var (handler, ajoutees) = Handler([]);

        Assert.Equal("Applique", (await Pousser(handler, Creation(null))).Statut);

        var cree = Assert.IsType<Echeancier>(Assert.Single(ajoutees));
        Assert.Equal(Active.Id, cree.AnneeScolaireId);
        Assert.Contains(nameof(Echeancier.AnneeScolaireId), cree.ObtenirHorodatagesChamps().Keys);
    }

    [Fact]
    public async Task Un_doublon_de_la_meme_annee_est_rejete_l_annee_suivante_acceptee()
    {
        var existant = new Echeancier(Ecole, Eleve, Type, Periode, Precedente.Id, 1000m, null);

        Assert.Equal("Rejete", (await Pousser(Handler([existant]).Handler, Creation(Precedente.Id))).Statut);
        Assert.Equal("Applique", (await Pousser(Handler([existant]).Handler, Creation(Active.Id))).Statut);
    }

    /// <summary>Finances, Travail 1a : deux postes hors ligne encaissent chacun 20 000 sur la même ligne. Le payé poussé par un poste
    /// est ignoré ; le serveur le recalcule à partir des paiements enregistrés (40 000) et l'horodate pour que tous les postes l'adoptent.</summary>
    [Fact]
    public async Task Le_paye_pousse_est_ignore_et_recalcule_a_partir_des_paiements()
    {
        var echeancier = new Echeancier(Ecole, Eleve, Type, Periode, Active.Id, 100_000m, null);
        echeancier.DefinirHorodatagesChamps(new Dictionary<string, DateTime> { [nameof(Echeancier.MontantPaye)] = DateTime.UtcNow.AddDays(-1) });
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var maintenant = DateTime.UtcNow;
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(maintenant);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("echeancier", echeancier.Id, It.IsAny<CancellationToken>())).ReturnsAsync(echeancier);
        var paiements = new Mock<IPaiementRepository>();
        paiements.Setup(p => p.SommeValideParEcheancierAsync(echeancier.Id, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync(40_000m);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            paiements: paiements.Object);
        var valeurs = new Dictionary<string, object?> { [nameof(Echeancier.MontantPaye)] = 20_000m, [nameof(Echeancier.Solde)] = 80_000m };
        var modification = new ChangementEntrantDto(Guid.NewGuid(), "echeancier", echeancier.Id, "Modification",
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => maintenant.AddMinutes(5)));

        var resultat = Assert.Single(await handler.Handle(new PousserChangementsCommand(Ecole, Guid.NewGuid(), [modification],
            Permissions: ["echeancier.modifier"], VersionProtocole: 2), CancellationToken.None));
        Assert.True(resultat.Statut != "Rejete", resultat.Motif);

        Assert.Equal(40_000m, echeancier.MontantPaye);
        Assert.Equal(60_000m, echeancier.Solde);
        Assert.Equal(maintenant, echeancier.ObtenirHorodatagesChamps()[nameof(Echeancier.MontantPaye)]);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private static (PousserChangementsHandler Handler, Mock<IUnitOfWork> Uow) Handler(Echeancier echeancier, decimal payeEnBase, DateTime maintenant,
        decimal dejaRembourse = 0m)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(maintenant);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("echeancier", echeancier.Id, It.IsAny<CancellationToken>())).ReturnsAsync(echeancier);
        var paiements = new Mock<IPaiementRepository>();
        paiements.Setup(p => p.SommeValideParEcheancierAsync(echeancier.Id, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync(payeEnBase);
        paiements.Setup(p => p.SommeRembourseeParEleveAsync(Eleve, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync(dejaRembourse);
        var echeanciers = new Mock<IEcheancierRepository>();
        echeanciers.Setup(e => e.ObtenirParEleveAsync(Eleve, Ecole, It.IsAny<CancellationToken>())).ReturnsAsync([echeancier]);
        return (new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            paiements: paiements.Object, echeanciers: echeanciers.Object), uow);
    }

    private static ChangementEntrantDto Changement(Guid id, string operation, Dictionary<string, object?> valeurs, DateTime horodatage) =>
        new(Guid.NewGuid(), "echeancier", id, operation,
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => horodatage));

    /// <summary>Finances, Travail 1a : un second poste qui crée le même frais (même identifiant) voit sa création fusionnée champ par
    /// champ, au lieu d'être répondue « Applique » sans rien faire.</summary>
    [Fact]
    public async Task La_seconde_creation_du_meme_frais_est_fusionnee()
    {
        var echeancier = new Echeancier(Ecole, Eleve, Type, Periode, Active.Id, 100_000m, null);
        var maintenant = DateTime.UtcNow;
        var (handler, _) = Handler(echeancier, 0m, maintenant);
        var echeance = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        var resultat = Assert.Single(await handler.Handle(new PousserChangementsCommand(Ecole, Guid.NewGuid(),
            [Changement(echeancier.Id, "Creation", new() { [nameof(Echeancier.Echeance)] = echeance }, maintenant.AddMinutes(1))],
            Permissions: ["echeancier.creer", "echeancier.modifier"], VersionProtocole: 2), CancellationToken.None));

        Assert.Equal("Fusionne", resultat.Statut);
        Assert.Equal(echeance, echeancier.Echeance);
    }

    /// <summary>Le serveur connaît tous les paiements : un poste en retard ne change plus le montant d'un frais déjà payé.</summary>
    [Fact]
    public async Task Le_montant_dun_frais_deja_paye_ne_change_plus()
    {
        var echeancier = new Echeancier(Ecole, Eleve, Type, Periode, Active.Id, 100_000m, null);
        var maintenant = DateTime.UtcNow;
        var (handler, _) = Handler(echeancier, 30_000m, maintenant);

        var resultat = Assert.Single(await handler.Handle(new PousserChangementsCommand(Ecole, Guid.NewGuid(),
            [Changement(echeancier.Id, "Modification", new() { [nameof(Echeancier.MontantTotal)] = 50_000m }, maintenant.AddMinutes(1))],
            Permissions: ["echeancier.modifier"], VersionProtocole: 2), CancellationToken.None));

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("déjà reçu un paiement", resultat.Motif);
    }

    private static async Task<ResultatChangementDto> Pousser(PousserChangementsHandler handler, ChangementEntrantDto changement, params string[] droits) =>
        Assert.Single(await handler.Handle(new PousserChangementsCommand(Ecole, Guid.NewGuid(), [changement], VersionProtocole: 2,
            UtilisateurId: Guid.NewGuid(), Permissions: droits), CancellationToken.None));

    /// <summary>Fusionner une création sur un frais existant revient à le modifier : le droit de modification est exigé.</summary>
    [Fact]
    public async Task Une_creation_fusionnee_exige_le_droit_de_modifier()
    {
        var echeancier = new Echeancier(Ecole, Eleve, Type, Periode, Active.Id, 100_000m, null);
        var maintenant = DateTime.UtcNow;
        var (handler, _) = Handler(echeancier, 0m, maintenant);

        var resultat = await Pousser(handler, Changement(echeancier.Id, "Creation", new() { [nameof(EntiteBase.EstSupprime)] = true }, maintenant.AddMinutes(1)),
            "echeancier.creer");

        Assert.Equal("Rejete", resultat.Statut);
        Assert.False(echeancier.EstSupprime);
    }

    /// <summary>Finances, Travail 1b : annuler un frais exige frais.annuler ; avec le droit, le serveur pose lui-même l'auteur.</summary>
    [Fact]
    public async Task Annuler_un_frais_depuis_un_poste_exige_frais_annuler()
    {
        var maintenant = DateTime.UtcNow;
        var valeurs = new Dictionary<string, object?> { [nameof(Echeancier.Etat)] = GenieSoft.Domain.Enums.EtatEcheancier.Annule, [nameof(Echeancier.MotifEtat)] = "Départ" };

        var sansDroit = new Echeancier(Ecole, Eleve, Type, Periode, Active.Id, 100_000m, null);
        var refus = await Pousser(Handler(sansDroit, 0m, maintenant).Handler, Changement(sansDroit.Id, "Modification", valeurs, maintenant.AddMinutes(1)),
            "echeancier.modifier");
        Assert.Equal("Rejete", refus.Statut);
        Assert.Contains("réservé", refus.Motif);

        var avecDroit = new Echeancier(Ecole, Eleve, Type, Periode, Active.Id, 100_000m, null);
        var ok = await Pousser(Handler(avecDroit, 0m, maintenant).Handler, Changement(avecDroit.Id, "Modification", valeurs, maintenant.AddMinutes(1)),
            "echeancier.modifier", "frais.annuler");
        Assert.True(ok.Statut != "Rejete", ok.Motif);
        Assert.Equal(GenieSoft.Domain.Enums.EtatEcheancier.Annule, avecDroit.Etat);
        Assert.NotNull(avecDroit.EtatChangePar);
        Assert.Equal(0m, avecDroit.Solde);
    }

    [Fact]
    public async Task Une_reduction_poussee_exige_frais_reduire()
    {
        var echeancier = new Echeancier(Ecole, Eleve, Type, Periode, Active.Id, 100_000m, null);
        var maintenant = DateTime.UtcNow;
        var resultat = await Pousser(Handler(echeancier, 0m, maintenant).Handler, Changement(echeancier.Id, "Modification",
            new() { [nameof(Echeancier.MontantReduction)] = 20_000m, [nameof(Echeancier.MotifReduction)] = "Bourse" }, maintenant.AddMinutes(1)),
            "echeancier.modifier");

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("réservé", resultat.Motif);
    }

    /// <summary>Rétablir un frais dont le payé a déjà été rendu ferait un crédit négatif : refusé.</summary>
    [Fact]
    public async Task Retablir_un_frais_deja_rembourse_est_refuse()
    {
        var maintenant = DateTime.UtcNow;
        var echeancier = new Echeancier(Ecole, Eleve, Type, Periode, Active.Id, 100_000m, null);
        echeancier.RecalculerPaiements(40_000m, maintenant);
        echeancier.Annuler("Départ", null, maintenant);

        var resultat = await Pousser(Handler(echeancier, 40_000m, maintenant, dejaRembourse: 40_000m).Handler, Changement(echeancier.Id, "Modification",
            new() { [nameof(Echeancier.Etat)] = GenieSoft.Domain.Enums.EtatEcheancier.Actif, [nameof(Echeancier.MotifEtat)] = "Retour" }, maintenant.AddMinutes(1)),
            "echeancier.modifier", "frais.annuler");

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("remboursé", resultat.Motif);
    }

    [Fact]
    public async Task Un_remboursement_pousse_hors_ligne_est_refuse()
    {
        var maintenant = DateTime.UtcNow;
        var echeancier = new Echeancier(Ecole, Eleve, Type, Periode, Active.Id, 100_000m, null);
        echeancier.RecalculerPaiements(110_000m, maintenant); // crédit de 10 000
        var (handler, _) = Handler(echeancier, 110_000m, maintenant);
        var valeurs = new Dictionary<string, object?>
        {
            [nameof(Remboursement.EleveId)] = Eleve, [nameof(Remboursement.Montant)] = 15_000m, [nameof(Remboursement.Motif)] = "Trop-perçu",
            [nameof(Remboursement.DateRemboursement)] = maintenant, [nameof(Remboursement.ModePaiementId)] = Guid.NewGuid(),
            [nameof(Remboursement.NumeroPiece)] = "RB-1",
        };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "remboursement", Guid.NewGuid(), "Creation",
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => maintenant));

        var resultat = await Pousser(handler, changement, "frais.rembourser");

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("connexion internet", resultat.Motif);
    }
}
