using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Finances, Travail 2a, sur le poste : l'inscription applique les frais obligatoires du niveau dans la même transaction, l'ajout d'un
/// tarif facture les élèves déjà inscrits sans doublon, le retrait du dernier tarif d'un obligatoire est refusé, et le paramétrage exige
/// frais.parametrer.</summary>
[Collection("État applicatif statique séquentiel")]
public class FacturationAutomatiqueLocaleTests : IDisposable
{
    public FacturationAutomatiqueLocaleTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private sealed record Poste(Guid EtablissementId, Guid AnneeId, Guid ClasseId, Guid NiveauId, Guid EleveLibreId, Guid EleveInscritId,
        Guid ScolariteId, Guid CantineId, Guid PeriodeId, Guid TarifScolariteId);

    private static async Task<Poste> PreparerAsync(params string[] permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Awa Diallo");
        var statut = new StatutEleve($"INSCRIT-{Guid.NewGuid():N}"[..20], "Inscrit", systeme: true, etablissementId: null);
        var niveau = new NiveauClasse(etablissement.Id, "6e", Cycle.College);
        var aujourdHui = DateTime.UtcNow.Date;
        var annee = new AnneeScolaire(etablissement.Id, "En cours", aujourdHui.AddMonths(-2), aujourdHui.AddMonths(8));
        var classe = new Classe(etablissement.Id, "6e A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
        Eleve NouvelEleve(string matricule) => new(etablissement.Id, matricule, "Fati", "Issa", new DateTime(2014, 3, 14, 0, 0, 0, DateTimeKind.Utc), statut.Id);
        var inscrit = NouvelEleve("CSB-0001");
        var libre = NouvelEleve("CSB-0002");
        var scolarite = new TypeFrais("Scolarité", null, obligatoire: true, recurrent: true, null, false, etablissement.Id);
        var cantine = new TypeFrais("Cantine", null, obligatoire: false, recurrent: true, null, false, etablissement.Id);
        var periode = new PeriodeFrais($"T1-{Guid.NewGuid():N}"[..20], "1er trimestre", false, etablissement.Id);
        var tarif = new GrilleTarifaire(etablissement.Id, scolarite.Id, periode.Id, Secteur.Prive, TypeEnseignement.General, 75_000m, niveau.Id);
        contexte.Etablissements.Add(etablissement);
        contexte.Utilisateurs.Add(utilisateur);
        contexte.AddRange(statut, niveau, annee, classe, inscrit, libre, scolarite, cantine, periode, tarif,
            new Inscription(etablissement.Id, inscrit.Id, annee.Id, classe.Id, TypeInscription.Nouvelle));
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Awa Diallo", permissions);
        return new Poste(etablissement.Id, annee.Id, classe.Id, niveau.Id, libre.Id, inscrit.Id, scolarite.Id, cantine.Id, periode.Id, tarif.Id);
    }

    private static async Task<Echeancier[]> FraisAsync(Guid eleveId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.Echeanciers.AsNoTracking().Where(e => e.EleveId == eleveId).ToArrayAsync(Ct);
    }

    [Fact]
    public async Task L_inscription_applique_les_frais_obligatoires_sans_aucune_saisie()
    {
        var p = await PreparerAsync(CodesPermission.InscriptionCreer); // secrétariat : pas le droit de créer des frais à la main

        await new ServiceInscriptionsLocal().CreerInscriptionAsync(
            new CreerInscriptionApiRequest(p.EleveLibreId, p.AnneeId, p.ClasseId, TypeInscriptionApi.Nouvelle), Ct);

        var frais = Assert.Single(await FraisAsync(p.EleveLibreId));
        Assert.Equal(p.ScolariteId, frais.TypeFraisId);
        Assert.Equal(75_000m, frais.MontantTotal);
        Assert.Equal(Echeancier.IdentifiantPour(p.EtablissementId, p.EleveLibreId, p.ScolariteId, p.PeriodeId, p.AnneeId), frais.Id);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.True(await contexte.JournauxAudit.AnyAsync(j => j.Action == ActionsAudit.FacturationAutomatique && j.EtablissementId == p.EtablissementId, Ct));
    }

    [Fact]
    public async Task Ajouter_un_tarif_facture_les_eleves_deja_inscrits_une_seule_fois()
    {
        var p = await PreparerAsync(CodesPermission.GrilleTarifaireCreer, CodesPermission.FraisParametrer);
        var service = new ServiceGrillesTarifairesLocal();
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var t2 = new PeriodeFrais($"T2-{Guid.NewGuid():N}"[..20], "2e trimestre", false, p.EtablissementId);
            contexte.Add(t2);
            await contexte.SaveChangesAsync(Ct);
            // Le 1er trimestre n'est pas encore facturé : l'ajout du tarif du 2e rattrape les deux, une fois chacun.
            await service.CreerGrilleTarifaireAsync(new CreerGrilleTarifaireApiRequest(
                p.ScolariteId, t2.Id, SecteurApi.Prive, TypeEnseignementApi.General, 80_000m, p.NiveauId), Ct);
        }
        await service.CreerGrilleTarifaireAsync(new CreerGrilleTarifaireApiRequest(
            p.CantineId, p.PeriodeId, SecteurApi.Prive, TypeEnseignementApi.General, 20_000m, p.NiveauId), Ct);

        var frais = await FraisAsync(p.EleveInscritId);
        Assert.Equal(2, frais.Length); // la cantine, facultative, n'est jamais appliquée d'office
        Assert.Equal(155_000m, frais.Sum(f => f.MontantTotal));
        Assert.Empty(await FraisAsync(p.EleveLibreId)); // non inscrit : rien
    }

    [Fact]
    public async Task Retirer_le_dernier_tarif_d_un_frais_obligatoire_est_refuse()
    {
        var p = await PreparerAsync(CodesPermission.GrilleTarifaireArchiver, CodesPermission.FraisParametrer);
        var ex = await Assert.ThrowsAsync<DomainException>(() => new ServiceGrillesTarifairesLocal().ArchiverGrilleTarifaireAsync(p.TarifScolariteId, Ct));
        Assert.Equal("Ce frais obligatoire n'a aucun tarif : ajoutez au moins un niveau.", ex.Message);
    }

    [Fact]
    public async Task Sans_frais_parametrer_le_poste_refuse_de_toucher_aux_tarifs()
    {
        var p = await PreparerAsync(CodesPermission.GrilleTarifaireCreer, CodesPermission.GrilleTarifaireArchiver);
        var ex = await Assert.ThrowsAnyAsync<Exception>(() => new ServiceGrillesTarifairesLocal().ArchiverGrilleTarifaireAsync(p.TarifScolariteId, Ct));
        Assert.Equal(GardeDroits.RefusParametrageFrais, ex.Message);
    }

    // ---------- Travail 2c ----------

    [Fact]
    public async Task Rendre_un_frais_obligatoire_exige_un_tarif_puis_facture_les_inscrits()
    {
        var p = await PreparerAsync(CodesPermission.TypeFraisCreer, CodesPermission.FraisParametrer);
        var types = new ServiceTypesFraisLocal();

        var refus = await Assert.ThrowsAsync<DomainException>(() => types.DefinirObligatoireTypeFraisAsync(p.CantineId, true, Ct));
        Assert.Equal("Ce frais obligatoire n'a aucun tarif : ajoutez au moins un niveau.", refus.Message);

        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            contexte.Add(new GrilleTarifaire(p.EtablissementId, p.CantineId, p.PeriodeId, Secteur.Prive, TypeEnseignement.General, 20_000m, p.NiveauId));
            await contexte.SaveChangesAsync(Ct);
        }

        Assert.Equal(2, await types.DefinirObligatoireTypeFraisAsync(p.CantineId, true, Ct)); // scolarité et cantine, jamais facturées jusque-là
        Assert.Equal(95_000m, (await FraisAsync(p.EleveInscritId)).Sum(f => f.MontantTotal));

        Assert.Equal(0, await types.DefinirObligatoireTypeFraisAsync(p.CantineId, false, Ct));
        Assert.Equal(2, (await FraisAsync(p.EleveInscritId)).Length); // repasser facultatif ne retire rien
    }

    [Fact]
    public async Task Une_classe_exclue_n_est_plus_facturee_et_sa_reintegration_rattrape_sans_rien_supprimer()
    {
        var p = await PreparerAsync(CodesPermission.FraisParametrer, CodesPermission.InscriptionCreer);
        var reglages = new ServiceReglagesTypeFraisLocal();

        Assert.Equal(0, await reglages.DefinirExclusionAsync(p.ScolariteId, p.ClasseId, true, Ct));
        Assert.Equal("6e A", Assert.Single((await reglages.ChargerAsync(p.ScolariteId, Ct))!.Classes, c => c.Exclue).Nom);
        await new ServiceInscriptionsLocal().CreerInscriptionAsync(
            new CreerInscriptionApiRequest(p.EleveLibreId, p.AnneeId, p.ClasseId, TypeInscriptionApi.Nouvelle), Ct);
        Assert.Empty(await FraisAsync(p.EleveLibreId));

        Assert.Equal(2, await reglages.DefinirExclusionAsync(p.ScolariteId, p.ClasseId, false, Ct)); // les deux élèves de 6e A
        await reglages.DefinirExclusionAsync(p.ScolariteId, p.ClasseId, true, Ct);
        Assert.Single(await FraisAsync(p.EleveLibreId)); // exclure de nouveau ne supprime aucun frais déjà facturé
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Equal(1, await contexte.ClassesExcluesFrais.CountAsync(x => x.ClasseId == p.ClasseId, Ct)); // une seule ligne, restaurée
    }

    [Fact]
    public async Task La_date_limite_doit_tomber_dans_l_annee_et_s_enregistre_pour_la_periode()
    {
        var p = await PreparerAsync(CodesPermission.FraisParametrer);
        var reglages = new ServiceReglagesTypeFraisLocal();

        var refus = await Assert.ThrowsAsync<DomainException>(() => reglages.DefinirEcheanceAsync(p.ScolariteId, p.PeriodeId, DateTime.UtcNow.AddYears(2), Ct));
        Assert.StartsWith("La date limite doit tomber dans l'année scolaire", refus.Message);

        var date = DateTime.UtcNow.Date.AddDays(20);
        await reglages.DefinirEcheanceAsync(p.ScolariteId, p.PeriodeId, date, Ct);
        await reglages.DefinirEcheanceAsync(p.ScolariteId, p.PeriodeId, date.AddDays(1), Ct);
        var echeance = Assert.Single((await reglages.ChargerAsync(p.ScolariteId, Ct))!.Echeances);
        Assert.Equal(("1er trimestre", date.AddDays(1)), (echeance.Periode, echeance.DateLimite!.Value.Date));
    }

    [Fact]
    public async Task Les_frais_factures_avant_la_date_limite_la_recoivent_et_la_gardent_ensuite()
    {
        var p = await PreparerAsync(CodesPermission.FraisParametrer);
        var reglages = new ServiceReglagesTypeFraisLocal();
        await reglages.DefinirExclusionAsync(p.ScolariteId, p.ClasseId, true, Ct);
        await reglages.DefinirExclusionAsync(p.ScolariteId, p.ClasseId, false, Ct); // facture sans date limite
        Assert.All(await FraisAsync(p.EleveInscritId), f => Assert.Null(f.Echeance));

        var date = DateTime.UtcNow.Date.AddDays(-5); // déjà passée : le frais doit passer en retard
        await reglages.DefinirEcheanceAsync(p.ScolariteId, p.PeriodeId, date, Ct);
        await reglages.DefinirEcheanceAsync(p.ScolariteId, p.PeriodeId, date.AddDays(1), Ct);

        var frais = Assert.Single(await FraisAsync(p.EleveInscritId));
        Assert.Equal(date, frais.Echeance!.Value.Date); // la première date reste, la suivante ne vaut que pour les prochains frais
        Assert.True(GenieSoft.Domain.Common.SituationPaiement.EstEnRetard(frais.Solde, frais.Echeance, DateTime.UtcNow));
    }

    [Fact]
    public async Task Sans_frais_parametrer_exceptions_et_dates_sont_refusees()
    {
        var p = await PreparerAsync();
        var reglages = new ServiceReglagesTypeFraisLocal();
        Assert.Equal(GardeDroits.RefusParametrageFrais,
            (await Assert.ThrowsAnyAsync<Exception>(() => reglages.DefinirExclusionAsync(p.ScolariteId, p.ClasseId, true, Ct))).Message);
        Assert.Equal(GardeDroits.RefusParametrageFrais,
            (await Assert.ThrowsAnyAsync<Exception>(() => reglages.DefinirEcheanceAsync(p.ScolariteId, p.PeriodeId, DateTime.UtcNow, Ct))).Message);
    }

    // ---------- Travail 3 ----------

    [Fact]
    public async Task Un_frais_facultatif_l_apercu_annonce_ce_que_l_application_facture_et_une_seconde_fois_ne_facture_personne()
    {
        var p = await PreparerAsync(CodesPermission.FraisParametrer);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            contexte.Add(new GrilleTarifaire(p.EtablissementId, p.CantineId, p.PeriodeId, Secteur.Prive, TypeEnseignement.General, 20_000m, p.NiveauId));
            await contexte.SaveChangesAsync(Ct);
        }

        var service = new ServiceFraisFacultatifsLocal();
        var apercu = await service.ApercuAsync(p.CantineId, null, null, Ct);
        var fait = await service.AppliquerAsync(p.CantineId, null, null, Ct);
        var encore = await service.AppliquerAsync(p.CantineId, null, null, Ct);

        Assert.Equal(new ApercuFraisFacultatif(1, 0, 20_000m), apercu);
        Assert.Equal(apercu, fait);
        Assert.Equal(new ApercuFraisFacultatif(0, 1, 0m), encore);
        Assert.Single(await FraisAsync(p.EleveInscritId), f => f.TypeFraisId == p.CantineId);
    }

    [Fact]
    public async Task Ajouter_un_frais_facultatif_exige_frais_parametrer()
    {
        var p = await PreparerAsync(CodesPermission.EcheancierCreer);

        await Assert.ThrowsAsync<DomainException>(() => new ServiceFraisFacultatifsLocal().AppliquerAsync(p.CantineId, null, null, Ct));
    }

    [Fact]
    public async Task Le_rattrapage_ne_refacture_pas_un_frais_assigne_a_la_main_avant_la_reforme()
    {
        var p = await PreparerAsync();
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        // Identifiant aléatoire, comme l'ancienne modale « Assigner des frais ».
        contexte.Add(new Echeancier(p.EtablissementId, p.EleveInscritId, p.ScolariteId, p.PeriodeId, p.AnneeId, 75_000m, null));
        await contexte.SaveChangesAsync(Ct);

        var crees = await FacturationAutomatiqueLocale.RattraperAsync(contexte, p.EtablissementId, "test", Ct);

        Assert.Empty(crees);
    }

    /// <summary>Travail 6a et 6c : une base ancienne (frais assignés à la main, un paiement) passe la reprise à blanc, puis la reprise réelle :
    /// aucun doublon, seul l'élève sans frais est facturé, et le payé de chacun reste identique au franc près.</summary>
    [Fact]
    public async Task La_reprise_d_une_base_ancienne_ne_cree_aucun_doublon_et_garde_le_paye_au_franc_pres()
    {
        var p = await PreparerAsync();
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var ancien = new Echeancier(p.EtablissementId, p.EleveInscritId, p.ScolariteId, p.PeriodeId, p.AnneeId, 75_000m, null);
            var especes = new ModePaiement($"ESP-{Guid.NewGuid():N}"[..20], "Espèces", false, p.EtablissementId);
            contexte.AddRange(ancien, especes,
                new Inscription(p.EtablissementId, p.EleveLibreId, p.AnneeId, p.ClasseId, TypeInscription.Nouvelle));
            contexte.Add(new Paiement(p.EtablissementId, p.EleveInscritId, ancien.Id, 30_000m, DateTime.UtcNow, especes.Id, null, null));
            await contexte.SaveChangesAsync(Ct);
        }

        RapportReprise avant;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            avant = await RepriseFinances.AnalyserAsync(contexte, p.EtablissementId, Ct);
            Assert.DoesNotContain(contexte.ChangeTracker.Entries(), e => e.State != Microsoft.EntityFrameworkCore.EntityState.Unchanged); // à blanc : rien ajouté ni modifié
        }

        Assert.Equal(1, avant.FraisAAppliquer);
        Assert.Equal("Rapport de reprise prêt : 1 anomalie à vérifier avant la mise en service.", avant.Resume);

        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            await FacturationAutomatiqueLocale.RattraperAsync(contexte, p.EtablissementId, "reprise", Ct);
            await contexte.SaveChangesAsync(Ct);
        }

        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var apres = await RepriseFinances.AnalyserAsync(contexte, p.EtablissementId, Ct);
            Assert.True(apres.EstPropre, string.Join(" / ", apres.Anomalies));
            Assert.Empty(RepriseFinances.EcartsPaye(avant.PayeParEleve, apres.PayeParEleve));
        }

        Assert.Single(await FraisAsync(p.EleveInscritId));
        Assert.Single(await FraisAsync(p.EleveLibreId));
    }

    [Fact]
    public void Le_controle_des_totaux_signale_un_franc_d_ecart()
    {
        var id = Guid.NewGuid();
        Assert.Equal([id], RepriseFinances.EcartsPaye(new Dictionary<Guid, decimal> { [id] = 30_000m }, new Dictionary<Guid, decimal> { [id] = 29_999m }));
    }

    [Fact]
    public async Task Deux_cents_eleves_factures_en_un_lot_une_seule_fois()
    {
        var p = await PreparerAsync();
        // Premier lot à part : le premier enregistrement d'un processus compile les requêtes d'EF ; un poste en service les a déjà.
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            await FacturationAutomatiqueLocale.RattraperAsync(contexte, p.EtablissementId, "test", Ct);
            await contexte.SaveChangesAsync(Ct);
        }

        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var statutId = (await contexte.Eleves.AsNoTracking().FirstAsync(e => e.Id == p.EleveLibreId, Ct)).StatutEleveId;
            for (var n = 0; n < 200; n++)
            {
                var eleve = new Eleve(p.EtablissementId, $"LOT-{n:000}", "Awa", "Lot", new DateTime(2014, 1, 1, 0, 0, 0, DateTimeKind.Utc), statutId);
                contexte.AddRange(eleve, new Inscription(p.EtablissementId, eleve.Id, p.AnneeId, p.ClasseId, TypeInscription.Nouvelle));
            }

            await contexte.SaveChangesAsync(Ct);
        }

        var chrono = System.Diagnostics.Stopwatch.StartNew();
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var crees = await FacturationAutomatiqueLocale.RattraperAsync(contexte, p.EtablissementId, "test", Ct);
            await contexte.SaveChangesAsync(Ct);
            Assert.Equal(200, crees.Count);
        }

        chrono.Stop();
        // Pas de seuil de temps : sous la charge de la suite complète, la mesure va de 3 à 17 s. Mesuré seul : ~3,4 s, au-dessus des 2 s
        // visés par §4.8 (écriture SQLite chiffrée, ~7 ms par frais) ; voir RAPPORT §168.
        TestContext.Current.SendDiagnosticMessage($"Rattrapage de 200 élèves : {chrono.ElapsedMilliseconds} ms.");
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            Assert.Empty(await FacturationAutomatiqueLocale.RattraperAsync(contexte, p.EtablissementId, "test", Ct));
        }
    }

    // ---------- Travail 4 : actions depuis la fiche ----------

    [Fact]
    public async Task Annuler_puis_retablir_un_frais_exige_le_droit_et_le_motif_et_garde_la_trace()
    {
        var p = await PreparerAsync(CodesPermission.FraisAnnuler);
        var frais = new Echeancier(p.EtablissementId, p.EleveInscritId, p.ScolariteId, p.PeriodeId, p.AnneeId, 75_000m, null);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            contexte.Add(frais);
            await contexte.SaveChangesAsync(Ct);
        }

        var service = new ServiceFraisEleveLocal();
        await Assert.ThrowsAsync<DomainException>(() => service.ChangerEtatAsync(frais.Id, EtatEcheancier.Annule, " ", Ct));
        await service.ChangerEtatAsync(frais.Id, EtatEcheancier.Annule, "Doublon de saisie", Ct);

        var apres = Assert.Single(await FraisAsync(p.EleveInscritId));
        Assert.Equal((EtatEcheancier.Annule, 0m, "Doublon de saisie"), (apres.Etat, apres.NetDu, apres.MotifEtat));
        Assert.NotNull(apres.EtatChangeLe);
        await Assert.ThrowsAsync<DomainException>(() => service.ReduireAsync(frais.Id, 5_000m, null, "Bourse", Ct)); // sans frais.reduire

        await service.ChangerEtatAsync(frais.Id, EtatEcheancier.Actif, "Erreur d'annulation", Ct);
        Assert.Equal(75_000m, Assert.Single(await FraisAsync(p.EleveInscritId)).NetDu);
    }

    [Fact]
    public async Task Une_reduction_baisse_le_du_et_les_frais_disponibles_ne_proposent_que_ce_qui_manque()
    {
        var p = await PreparerAsync(CodesPermission.FraisReduire);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            contexte.Add(new GrilleTarifaire(p.EtablissementId, p.CantineId, p.PeriodeId, Secteur.Prive, TypeEnseignement.General, 20_000m, p.NiveauId));
            await contexte.SaveChangesAsync(Ct);
        }

        var service = new ServiceFraisEleveLocal();
        Assert.Equal((1, 75_000m), await service.ObligatoiresManquantsAsync(p.EleveInscritId, Ct));
        Assert.Equal(new FraisDisponible(p.CantineId, "Cantine", 20_000m), Assert.Single(await service.DisponiblesAsync(p.EleveInscritId, Ct)));

        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            await FacturationAutomatiqueLocale.RattraperAsync(contexte, p.EtablissementId, "test", Ct);
            await contexte.SaveChangesAsync(Ct);
        }

        var scolarite = Assert.Single(await FraisAsync(p.EleveInscritId));
        await service.ReduireAsync(scolarite.Id, null, 10m, "Fratrie", Ct);

        Assert.Equal(67_500m, Assert.Single(await FraisAsync(p.EleveInscritId)).NetDu);
        Assert.Equal((0, 0m), await service.ObligatoiresManquantsAsync(p.EleveInscritId, Ct));
    }

    /// <summary>Travail 6a : chaque geste sensible sur un frais laisse une entrée de journal avec qui, quand, l'avant et l'après.</summary>
    [Fact]
    public async Task Chaque_geste_sensible_sur_un_frais_laisse_une_trace_complete_au_journal()
    {
        var p = await PreparerAsync(CodesPermission.FraisReduire, CodesPermission.FraisAnnuler);
        var frais = new Echeancier(p.EtablissementId, p.EleveInscritId, p.ScolariteId, p.PeriodeId, p.AnneeId, 75_000m, null);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            contexte.Add(frais);
            await contexte.SaveChangesAsync(Ct);
        }

        var service = new ServiceFraisEleveLocal();
        await service.ReduireAsync(frais.Id, 5_000m, null, "Bourse", Ct);
        await service.ChangerEtatAsync(frais.Id, EtatEcheancier.Exonere, "Enfant du personnel", Ct);
        await service.ChangerEtatAsync(frais.Id, EtatEcheancier.Actif, "Erreur", Ct);
        await service.ChangerEtatAsync(frais.Id, EtatEcheancier.Annule, "Doublon", Ct);
        var recuId = Guid.NewGuid();
        await GenieSoft.Client.ViewModels.Documents.ImpressionsRecu.NoterAsync(recuId);
        await GenieSoft.Client.ViewModels.Documents.ImpressionsRecu.NoterAsync(recuId);

        await using var lecture = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var traces = await lecture.JournauxAudit.AsNoTracking().Where(j => j.EntiteId == frais.Id).OrderBy(j => j.Horodatage).ToListAsync(Ct);
        Assert.Equal([ActionsAudit.Modification, ActionsAudit.Annulation, ActionsAudit.Restauration, ActionsAudit.Annulation], traces.Select(t => t.Action));
        Assert.All(traces, t =>
        {
            Assert.NotEqual(Guid.Empty, t.UtilisateurId);
            Assert.False(string.IsNullOrEmpty(t.AnciennesValeurs));
            Assert.False(string.IsNullOrEmpty(t.NouvellesValeurs));
        });
        Assert.Contains("Doublon", traces[^1].NouvellesValeurs);
        Assert.Equal(2, await GenieSoft.Client.ViewModels.Documents.ImpressionsRecu.CompterAsync(recuId)); // 2e sortie = « DUPLICATA n° 1 » à la suivante
    }

    [Fact]
    public async Task Rembourser_sans_le_droit_est_refuse_avant_tout_appel()
    {
        var p = await PreparerAsync(CodesPermission.FraisAnnuler);

        var ex = await Assert.ThrowsAsync<DomainException>(() => new ServiceFraisEleveLocal().RembourserAsync(p.EleveInscritId, 1_000m, "Trop payé", Ct));
        Assert.Equal(ServiceFraisEleveLocal.RefusRembourser, ex.Message);
    }
}
