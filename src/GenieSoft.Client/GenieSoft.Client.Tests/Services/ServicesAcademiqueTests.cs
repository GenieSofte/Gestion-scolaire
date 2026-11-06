using System;
using System.Collections.Generic;
using System.Linq;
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

/// <summary>Services locaux (SQLite) de Paramètres &gt; Académique (RAPPORT.md §96, Phase 1) : contrôle des droits sur le poste, règles du
/// Domaine appliquées HORS LIGNE, trace d'audit dans la même sauvegarde, garde des dépendants à l'archivage, et le filtre « archivé »
/// des dépôts locaux — absent jusqu'ici pour quatre ressources, si bien qu'« Archiver » ne retirait rien des listes.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServicesAcademiqueTests : IDisposable
{
    public ServicesAcademiqueTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static readonly DateTime Debut = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fin = new(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Crée un VRAI établissement et un VRAI utilisateur dans la base locale de test, pointe la configuration du poste dessus et,
    /// si des permissions sont données, ouvre la session. Aucune permission donnée = aucune session ouverte (les gardes ne s'appliquent alors pas).</summary>
    private static async Task<(Guid EtablissementId, Guid UtilisateurId)> PreparerAsync(params string[]? permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Utilisateur Test");
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        if (permissions is { Length: > 0 })
        {
            SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Utilisateur Test", permissions);
        }

        return (etablissement.Id, utilisateur.Id);
    }

    private static async Task<List<JournalAudit>> LireAuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).OrderBy(a => a.Horodatage).ToListAsync(Ct);
    }

    /// <summary>Sérialise comme JournalAuditDecisions.Ajouter (correctif du 2026-10-17) : les
    /// valeurs attendues d'une trace d'audit s'écrivent comme le dictionnaire que le service produit,
    /// jamais comme une chaîne JSON écrite à la main (fragile face à l'échappement Unicode par défaut).</summary>
    private static string Json(IReadOnlyDictionary<string, object?> valeurs) => System.Text.Json.JsonSerializer.Serialize(valeurs);

    private static async Task<Guid> CreerAnneeAsync(string libelle = "2026-2027", DateTime? debut = null, DateTime? fin = null) =>
        await new ServiceAnneesScolairesLocal().CreerAnneeScolaireAsync(new CreerAnneeScolaireApiRequest(libelle, debut ?? Debut, fin ?? Fin), Ct);

    private static async Task<Guid> CreerNiveauAsync(string nom = "6ème", CycleApi cycle = CycleApi.College) =>
        await new ServiceNiveauxClassesLocal().CreerNiveauClasseAsync(new CreerNiveauClasseApiRequest(nom, cycle), Ct);

    private static async Task<Guid> InsererClasseAsync(Guid etablissementId, Guid niveauId, Guid anneeId, Guid? filiereId = null)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var classe = new Classe(etablissementId, $"Classe {Guid.NewGuid():N}"[..14], niveauId, anneeId, Cycle.College, TypeEnseignement.General, filiereId);
        contexte.Classes.Add(classe);
        await contexte.SaveChangesAsync(Ct);
        return classe.Id;
    }

    // ---------- Le filtre « archivé » des dépôts locaux ----------

    [Fact]
    public async Task Une_annee_archivee_disparait_de_la_liste_comme_ses_periodes()
    {
        await PreparerAsync();
        var annees = new ServiceAnneesScolairesLocal();
        var periodes = new ServicePeriodesNotationLocal();
        var anneeId = await CreerAnneeAsync();
        await periodes.CreerPeriodeNotationAsync(new CreerPeriodeNotationApiRequest(anneeId, "Trimestre 1", Debut, new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc)), Ct);
        Assert.Single(await annees.ObtenirAnneesScolairesAsync(Ct));
        Assert.Single(await periodes.ObtenirPeriodesNotationAsync(Ct));

        await annees.ArchiverAnneeScolaireAsync(anneeId, Ct);

        Assert.Empty(await annees.ObtenirAnneesScolairesAsync(Ct));
        Assert.Empty(await periodes.ObtenirPeriodesNotationAsync(Ct));
    }

    [Fact]
    public async Task Un_niveau_et_un_type_d_evaluation_archives_disparaissent_des_listes()
    {
        await PreparerAsync();
        var niveaux = new ServiceNiveauxClassesLocal();
        var types = new ServiceTypesEvaluationLocal();
        var niveauId = await CreerNiveauAsync();
        var typeId = await types.CreerTypeEvaluationAsync(new CreerTypeEvaluationApiRequest("TP", "Travaux pratiques"), Ct);

        await niveaux.ArchiverNiveauClasseAsync(niveauId, Ct);
        await types.ArchiverTypeEvaluationAsync(typeId, Ct);

        Assert.Empty(await niveaux.ObtenirNiveauxClassesAsync(Ct));
        Assert.DoesNotContain(await types.ObtenirTypesEvaluationAsync(Ct), t => t.Id == typeId);
    }

    // ---------- Années scolaires ----------

    [Fact]
    public async Task Creer_une_annee_sans_la_permission_est_refuse_et_rien_n_est_ecrit()
    {
        var (etablissementId, _) = await PreparerAsync("eleve.consulter");

        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerAnneeAsync());

        Assert.Equal("Vous n'avez pas le droit de créer une année scolaire. Demandez à un administrateur de le faire.", erreur.Message);
        Assert.Empty(await new ServiceAnneesScolairesLocal().ObtenirAnneesScolairesAsync(Ct));
        Assert.Empty(await LireAuditAsync(etablissementId));
    }

    [Fact]
    public async Task Creer_une_annee_normalise_le_libelle_et_les_dates_et_laisse_une_trace_d_audit()
    {
        var (etablissementId, utilisateurId) = await PreparerAsync(CodesPermission.AnneeScolaireCreer);

        // Début saisi « la veille à 23:00 » (poste en UTC+1) : le jour voulu est bien le 1er septembre.
        var id = await CreerAnneeAsync("  2026-2027 ", new DateTime(2026, 8, 31, 23, 0, 0, DateTimeKind.Utc), Fin);

        var annee = Assert.Single(await new ServiceAnneesScolairesLocal().ObtenirAnneesScolairesAsync(Ct));
        Assert.Equal("2026-2027", annee.Libelle);
        Assert.Equal(Debut, annee.DateDebut);
        var audit = Assert.Single(await LireAuditAsync(etablissementId));
        Assert.Equal(ActionsAudit.Creation, audit.Action);
        Assert.Equal(ModulesAudit.Academique, audit.Module);
        Assert.Equal(nameof(AnneeScolaire), audit.TypeEntite);
        Assert.Equal(id, audit.EntiteId);
        Assert.Equal(utilisateurId, audit.UtilisateurId);
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Libelle"] = "2026-2027", ["DateDebut"] = "01/09/2026", ["DateFin"] = "30/06/2027" }),
            audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Le_service_refuse_un_libelle_en_double_et_un_chevauchement_meme_sans_passer_par_l_ecran()
    {
        await PreparerAsync();
        await CreerAnneeAsync();

        var doublon = await Assert.ThrowsAsync<DomainException>(() => CreerAnneeAsync("2026-2027", new DateTime(2030, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2031, 6, 30, 0, 0, 0, DateTimeKind.Utc)));
        var chevauche = await Assert.ThrowsAsync<DomainException>(() => CreerAnneeAsync("Autre", new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 12, 31, 0, 0, 0, DateTimeKind.Utc)));

        Assert.Equal("Une année nommée 2026-2027 existe déjà.", doublon.Message);
        Assert.StartsWith("Ces dates chevauchent celles de l'année 2026-2027", chevauche.Message);
        Assert.Single(await new ServiceAnneesScolairesLocal().ObtenirAnneesScolairesAsync(Ct));
    }

    [Fact]
    public async Task Modifier_une_annee_sans_la_permission_est_refuse()
    {
        await PreparerAsync();
        var id = await CreerAnneeAsync();
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            new ServiceAnneesScolairesLocal().ModifierAnneeScolaireAsync(id, new ModifierAnneeScolaireApiRequest("Autre", Debut, Fin), Ct));

        Assert.StartsWith("Vous n'avez pas le droit de modifier une année scolaire.", erreur.Message);
    }

    [Fact]
    public async Task Reduire_une_annee_sous_une_de_ses_periodes_est_refuse_et_une_modification_valide_est_auditee_avant_apres()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.AnneeScolaireCreer, CodesPermission.AnneeScolaireModifier, CodesPermission.PeriodeNotationCreer);
        var annees = new ServiceAnneesScolairesLocal();
        var id = await CreerAnneeAsync();
        await new ServicePeriodesNotationLocal().CreerPeriodeNotationAsync(
            new CreerPeriodeNotationApiRequest(id, "Trimestre 3", new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc), Fin), Ct);

        var refus = await Assert.ThrowsAsync<DomainException>(() =>
            annees.ModifierAnneeScolaireAsync(id, new ModifierAnneeScolaireApiRequest("2026-2027", Debut, new DateTime(2027, 5, 31, 0, 0, 0, DateTimeKind.Utc)), Ct));
        Assert.Contains("dépasserait la fin de l'année", refus.Message);

        await annees.ModifierAnneeScolaireAsync(id, new ModifierAnneeScolaireApiRequest("2026-2027 (révisée)", Debut, new DateTime(2027, 7, 15, 0, 0, 0, DateTimeKind.Utc)), Ct);

        var maj = Assert.Single(await annees.ObtenirAnneesScolairesAsync(Ct));
        Assert.Equal("2026-2027 (révisée)", maj.Libelle);
        var modification = (await LireAuditAsync(etablissementId)).Single(a => a.Action == ActionsAudit.Modification);
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Libelle"] = "2026-2027", ["DateDebut"] = "01/09/2026", ["DateFin"] = "30/06/2027" }),
            modification.AnciennesValeurs);
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Libelle"] = "2026-2027 (révisée)", ["DateDebut"] = "01/09/2026", ["DateFin"] = "15/07/2027" }),
            modification.NouvellesValeurs);
    }

    [Fact]
    public async Task Archiver_une_annee_qui_contient_une_classe_est_refuse_avec_le_decompte()
    {
        var (etablissementId, _) = await PreparerAsync();
        var anneeId = await CreerAnneeAsync();
        var niveauId = await CreerNiveauAsync();
        await InsererClasseAsync(etablissementId, niveauId, anneeId);
        await InsererClasseAsync(etablissementId, niveauId, anneeId);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => new ServiceAnneesScolairesLocal().ArchiverAnneeScolaireAsync(anneeId, Ct));

        Assert.Equal("2026-2027 contient 2 classes : elle ne peut pas être archivée.", erreur.Message);
        Assert.Single(await new ServiceAnneesScolairesLocal().ObtenirAnneesScolairesAsync(Ct));
    }

    [Fact]
    public async Task Archiver_une_annee_vide_archive_aussi_ses_periodes_et_laisse_une_trace()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.AnneeScolaireCreer, CodesPermission.AnneeScolaireArchiver, CodesPermission.PeriodeNotationCreer);
        var anneeId = await CreerAnneeAsync();
        await new ServicePeriodesNotationLocal().CreerPeriodeNotationAsync(new CreerPeriodeNotationApiRequest(anneeId, "Semestre 1", Debut, new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc)), Ct);

        await new ServiceAnneesScolairesLocal().ArchiverAnneeScolaireAsync(anneeId, Ct);

        Assert.Empty(await new ServiceAnneesScolairesLocal().ObtenirAnneesScolairesAsync(Ct));
        Assert.Empty(await new ServicePeriodesNotationLocal().ObtenirPeriodesNotationAsync(Ct));
        Assert.Contains(await LireAuditAsync(etablissementId), a => a.Action == ActionsAudit.Archivage && a.TypeEntite == nameof(AnneeScolaire) && a.EntiteId == anneeId);
    }

    // ---------- Périodes de notation ----------

    [Fact]
    public async Task Une_periode_hors_de_son_annee_ou_qui_chevauche_une_autre_est_refusee_par_le_service()
    {
        await PreparerAsync();
        var anneeId = await CreerAnneeAsync();
        var periodes = new ServicePeriodesNotationLocal();
        await periodes.CreerPeriodeNotationAsync(new CreerPeriodeNotationApiRequest(anneeId, "Trimestre 1", Debut, new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc)), Ct);

        var dehors = await Assert.ThrowsAsync<DomainException>(() =>
            periodes.CreerPeriodeNotationAsync(new CreerPeriodeNotationApiRequest(anneeId, "Trimestre 2", new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 8, 31, 0, 0, 0, DateTimeKind.Utc)), Ct));
        var chevauche = await Assert.ThrowsAsync<DomainException>(() =>
            periodes.CreerPeriodeNotationAsync(new CreerPeriodeNotationApiRequest(anneeId, "Trimestre 2", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc)), Ct));

        Assert.StartsWith("Cette période dépasse les dates de l'année 2026-2027", dehors.Message);
        Assert.StartsWith("Cette période chevauche « Trimestre 1 »", chevauche.Message);
        Assert.Single(await periodes.ObtenirPeriodesNotationAsync(Ct));
    }

    [Fact]
    public async Task L_etat_en_cours_d_une_periode_est_calcule_d_apres_les_dates_du_jour()
    {
        await PreparerAsync();
        var aujourdhui = DateTime.Today;
        var anneeId = await CreerAnneeAsync("Courante", DateTime.SpecifyKind(aujourdhui.AddMonths(-4), DateTimeKind.Utc), DateTime.SpecifyKind(aujourdhui.AddMonths(8), DateTimeKind.Utc));
        var periodes = new ServicePeriodesNotationLocal();
        await periodes.CreerPeriodeNotationAsync(new CreerPeriodeNotationApiRequest(anneeId, "Passée", DateTime.SpecifyKind(aujourdhui.AddMonths(-4), DateTimeKind.Utc), DateTime.SpecifyKind(aujourdhui.AddMonths(-2), DateTimeKind.Utc)), Ct);
        await periodes.CreerPeriodeNotationAsync(new CreerPeriodeNotationApiRequest(anneeId, "Actuelle", DateTime.SpecifyKind(aujourdhui.AddMonths(-1), DateTimeKind.Utc), DateTime.SpecifyKind(aujourdhui.AddMonths(2), DateTimeKind.Utc)), Ct);

        var liste = await periodes.ObtenirPeriodesNotationAsync(Ct);

        Assert.False(liste.Single(p => p.Nom == "Passée").EnCours);
        Assert.True(liste.Single(p => p.Nom == "Actuelle").EnCours);
    }

    // ---------- Niveaux de classe ----------

    [Fact]
    public async Task Un_niveau_en_double_dans_le_cycle_est_refuse_et_un_autre_cycle_l_accepte()
    {
        await PreparerAsync();
        await CreerNiveauAsync("6ème", CycleApi.College);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerNiveauAsync("6EME", CycleApi.College));
        var autreCycle = await CreerNiveauAsync("6EME", CycleApi.Lycee);

        Assert.Equal("Un niveau nommé 6EME existe déjà dans le cycle Collège.", erreur.Message);
        Assert.NotEqual(Guid.Empty, autreCycle);
    }

    [Fact]
    public async Task Un_cycle_est_limite_a_vingt_niveaux()
    {
        await PreparerAsync();
        for (var i = 1; i <= 20; i++) await CreerNiveauAsync($"Niveau {i}", CycleApi.Primaire);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerNiveauAsync("Niveau 21", CycleApi.Primaire));

        Assert.Equal("Le cycle Primaire compte déjà 20 niveaux : c'est le maximum.", erreur.Message);
    }

    [Fact]
    public async Task Renommer_un_niveau_avec_le_nom_d_un_autre_est_refuse_mais_garder_son_propre_nom_est_permis()
    {
        await PreparerAsync();
        var sixieme = await CreerNiveauAsync("6ème");
        await CreerNiveauAsync("5ème");
        var service = new ServiceNiveauxClassesLocal();

        var erreur = await Assert.ThrowsAsync<DomainException>(() => service.ModifierNiveauClasseAsync(sixieme, new ModifierNiveauClasseApiRequest("5eme", null), Ct));
        await service.ModifierNiveauClasseAsync(sixieme, new ModifierNiveauClasseApiRequest("6ème", TypeExamenApi.Bepc), Ct);

        Assert.Equal("Un niveau nommé 5eme existe déjà dans le cycle Collège.", erreur.Message);
        Assert.Equal(TypeExamenApi.Bepc, (await service.ObtenirNiveauxClassesAsync(Ct)).Single(n => n.Id == sixieme).TypeExamenAssocie);
    }

    [Fact]
    public async Task Archiver_un_niveau_utilise_par_une_classe_est_refuse()
    {
        var (etablissementId, _) = await PreparerAsync();
        var anneeId = await CreerAnneeAsync();
        var niveauId = await CreerNiveauAsync("6ème");
        await InsererClasseAsync(etablissementId, niveauId, anneeId);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => new ServiceNiveauxClassesLocal().ArchiverNiveauClasseAsync(niveauId, Ct));

        Assert.Equal("Le niveau 6ème est utilisé par 1 classe : il ne peut pas être archivé.", erreur.Message);
        Assert.Single(await new ServiceNiveauxClassesLocal().ObtenirNiveauxClassesAsync(Ct));
    }

    [Fact]
    public async Task Sans_la_permission_un_niveau_ne_se_cree_ni_ne_s_archive()
    {
        await PreparerAsync();
        var niveauId = await CreerNiveauAsync();
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);

        var creation = await Assert.ThrowsAsync<DomainException>(() => CreerNiveauAsync("5ème"));
        var archivage = await Assert.ThrowsAsync<DomainException>(() => new ServiceNiveauxClassesLocal().ArchiverNiveauClasseAsync(niveauId, Ct));

        Assert.StartsWith("Vous n'avez pas le droit de créer un niveau scolaire.", creation.Message);
        Assert.StartsWith("Vous n'avez pas le droit d'archiver un niveau scolaire.", archivage.Message);
    }

    // ---------- Types d'évaluation ----------

    [Fact]
    public async Task Un_code_reserve_a_un_type_systeme_est_refuse_et_le_code_est_normalise_en_majuscules()
    {
        await PreparerAsync();
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            contexte.TypesEvaluation.Add(new TypeEvaluation($"SYS{Guid.NewGuid():N}"[..12], "Type système de test", systeme: true, etablissementId: null));
            await contexte.SaveChangesAsync(Ct);
        }

        var service = new ServiceTypesEvaluationLocal();
        var systeme = (await service.ObtenirTypesEvaluationAsync(Ct)).First(t => t.Systeme && t.Libelle == "Type système de test");

        var erreur = await Assert.ThrowsAsync<DomainException>(() => service.CreerTypeEvaluationAsync(new CreerTypeEvaluationApiRequest(systeme.Code.ToLowerInvariant(), "Autre libellé"), Ct));
        var id = await service.CreerTypeEvaluationAsync(new CreerTypeEvaluationApiRequest("tp", "  Travaux pratiques "), Ct);

        Assert.Equal("Ce code est réservé à un type fourni par GénieSchool. Choisissez-en un autre.", erreur.Message);
        var cree = (await service.ObtenirTypesEvaluationAsync(Ct)).Single(t => t.Id == id);
        Assert.Equal("TP", cree.Code);
        Assert.Equal("Travaux pratiques", cree.Libelle);
    }

    [Fact]
    public async Task Renommer_un_type_ne_change_jamais_son_code()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.TypeEvaluationCreer, CodesPermission.TypeEvaluationModifier);
        var service = new ServiceTypesEvaluationLocal();
        var id = await service.CreerTypeEvaluationAsync(new CreerTypeEvaluationApiRequest("TP", "Travaux pratiques"), Ct);

        await service.ModifierTypeEvaluationAsync(id, new ModifierTypeEvaluationApiRequest("AUTRE", "Travaux pratiques notés"), Ct);

        var type = (await service.ObtenirTypesEvaluationAsync(Ct)).Single(t => t.Id == id);
        Assert.Equal("TP", type.Code);
        Assert.Equal("Travaux pratiques notés", type.Libelle);
        var audit = (await LireAuditAsync(etablissementId)).Single(a => a.Action == ActionsAudit.Modification);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Code"] = "TP", ["Libelle"] = "Travaux pratiques", ["Categorie"] = "Pratique" }), audit.AnciennesValeurs);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Code"] = "TP", ["Libelle"] = "Travaux pratiques notés", ["Categorie"] = "Pratique" }), audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Archiver_un_type_utilise_par_une_evaluation_est_refuse()
    {
        var (etablissementId, _) = await PreparerAsync();
        var anneeId = await CreerAnneeAsync();
        var niveauId = await CreerNiveauAsync();
        var classeId = await InsererClasseAsync(etablissementId, niveauId, anneeId);
        var typeId = await new ServiceTypesEvaluationLocal().CreerTypeEvaluationAsync(new CreerTypeEvaluationApiRequest("TP", "Travaux pratiques"), Ct);
        var periodeId = await new ServicePeriodesNotationLocal().CreerPeriodeNotationAsync(new CreerPeriodeNotationApiRequest(anneeId, "Trimestre 1", Debut, new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc)), Ct);
        await InsererEvaluationAsync(etablissementId, periodeId, classeId, typeId);

        var erreurType = await Assert.ThrowsAsync<DomainException>(() => new ServiceTypesEvaluationLocal().ArchiverTypeEvaluationAsync(typeId, Ct));
        var erreurPeriode = await Assert.ThrowsAsync<DomainException>(() => new ServicePeriodesNotationLocal().ArchiverPeriodeNotationAsync(periodeId, Ct));
        var erreurAnnee = await Assert.ThrowsAsync<DomainException>(() => new ServiceAnneesScolairesLocal().ArchiverAnneeScolaireAsync(anneeId, Ct));

        Assert.Equal("Le type « Travaux pratiques » est utilisé par 1 évaluation : il ne peut pas être archivé. Vous pouvez en modifier le libellé.", erreurType.Message);
        Assert.Equal("La période Trimestre 1 contient 1 évaluation : elle ne peut pas être archivée.", erreurPeriode.Message);
        Assert.Contains("contient 1 classe et 1 évaluation", erreurAnnee.Message);
    }

    private static async Task InsererEvaluationAsync(Guid etablissementId, Guid periodeId, Guid classeId, Guid typeId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var statut = new StatutEnseignant($"ST{Guid.NewGuid():N}"[..10], "Permanent", systeme: false, etablissementId);
        var enseignant = new Enseignant(etablissementId, "Awa", "Diallo", statut.Id);
        var matiere = new Matiere(etablissementId, "Maths");
        contexte.StatutsEnseignants.Add(statut);
        contexte.Enseignants.Add(enseignant);
        contexte.Matieres.Add(matiere);
        await contexte.SaveChangesAsync(Ct);

        contexte.Evaluations.Add(new Evaluation(etablissementId, periodeId, classeId, matiere.Id, enseignant.Id, typeId, "Devoir 1", Debut.AddDays(10)));
        await contexte.SaveChangesAsync(Ct);
    }

    // ---------- Statuts ----------

    [Fact]
    public async Task Un_statut_d_eleve_en_double_est_refuse_et_sa_creation_est_auditee()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.StatutEleveCreer);
        var service = new ServiceStatutsElevesLocal();
        await service.CreerStatutEleveAsync(new CreerStatutEleveApiRequest("ABANDON", "Abandon", false), Ct);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => service.CreerStatutEleveAsync(new CreerStatutEleveApiRequest("ABANDON", "abandon", false), Ct));

        Assert.Equal("Un statut équivalent existe déjà.", erreur.Message);
        Assert.Single(await service.ObtenirStatutsElevesAsync(Ct), s => !s.Systeme);
        var audit = Assert.Single(await LireAuditAsync(etablissementId));
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Code"] = "ABANDON", ["Libelle"] = "Abandon", ["CompteCommeActif"] = false }),
            audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Les_statuts_se_creent_seulement_avec_leur_permission()
    {
        await PreparerAsync("eleve.consulter");

        var eleve = await Assert.ThrowsAsync<DomainException>(() => new ServiceStatutsElevesLocal().CreerStatutEleveAsync(new CreerStatutEleveApiRequest("X", "Exclu", false), Ct));
        var enseignant = await Assert.ThrowsAsync<DomainException>(() => new ServiceStatutsEnseignantsLocal().CreerStatutEnseignantAsync(new CreerStatutEnseignantApiRequest("X", "Vacataire"), Ct));

        Assert.StartsWith("Vous n'avez pas le droit de créer un statut d'élève.", eleve.Message);
        Assert.StartsWith("Vous n'avez pas le droit de créer un statut d'enseignant.", enseignant.Message);
    }

    [Fact]
    public async Task Un_statut_d_enseignant_en_double_est_refuse()
    {
        await PreparerAsync();
        var service = new ServiceStatutsEnseignantsLocal();
        await service.CreerStatutEnseignantAsync(new CreerStatutEnseignantApiRequest("PERMANENT", "Permanent"), Ct);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => service.CreerStatutEnseignantAsync(new CreerStatutEnseignantApiRequest("PERMANENT", "permanent"), Ct));

        Assert.Equal("Un statut équivalent existe déjà.", erreur.Message);
    }

    // ---------- Filières ----------

    [Fact]
    public async Task Une_filiere_en_double_dans_son_type_est_refusee_et_une_filiere_utilisee_ne_s_archive_pas()
    {
        var (etablissementId, _) = await PreparerAsync();
        var types = new ServiceTypesFilieresLocal();
        var filieres = new ServiceFilieresLocal();
        var typeId = await types.CreerTypeFiliereAsync(new CreerTypeFiliereApiRequest("bts", "Brevet de technicien supérieur"), Ct);
        var filiereId = await filieres.CreerFiliereAsync(new CreerFiliereApiRequest("Électricité", typeId), Ct);

        var doublon = await Assert.ThrowsAsync<DomainException>(() => filieres.CreerFiliereAsync(new CreerFiliereApiRequest("ELECTRICITE", typeId), Ct));

        Assert.Equal("Une filière nommée ELECTRICITE existe déjà dans ce type.", doublon.Message);
        Assert.Equal("BTS", (await types.ObtenirTypesFilieresAsync(Ct)).Single(t => t.Id == typeId).Code);

        var anneeId = await CreerAnneeAsync();
        var niveauId = await CreerNiveauAsync();
        await InsererClasseAsync(etablissementId, niveauId, anneeId, filiereId);

        var utilisee = await Assert.ThrowsAsync<DomainException>(() => filieres.ArchiverFiliereAsync(filiereId, Ct));
        Assert.Equal("La filière Électricité est utilisée par 1 classe : elle ne peut pas être archivée.", utilisee.Message);
    }

    [Fact]
    public async Task Un_code_de_type_de_filiere_avec_un_espace_est_refuse()
    {
        await PreparerAsync();

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            new ServiceTypesFilieresLocal().CreerTypeFiliereAsync(new CreerTypeFiliereApiRequest("MON TYPE", "Mon type"), Ct));

        Assert.Equal("Le code ne peut contenir que des lettres, des chiffres, « - » et « _ » (sans espace ni accent).", erreur.Message);
    }

    // ---------- Réglages académiques ----------

    [Fact]
    public async Task Les_reglages_hors_bornes_sont_refuses_par_le_service()
    {
        await PreparerAsync();
        var service = new ServiceEtablissementLocal();

        var seuil = await Assert.ThrowsAsync<DomainException>(() => service.ModifierParametresAcademiquesAsync(new ModifierParametresAcademiquesEtablissementApiRequest(25m, 5, 60, true, false), Ct));
        var delai = await Assert.ThrowsAsync<DomainException>(() => service.ModifierParametresAcademiquesAsync(new ModifierParametresAcademiquesEtablissementApiRequest(10m, 400, 60, true, false), Ct));
        var capacite = await Assert.ThrowsAsync<DomainException>(() => service.ModifierParametresAcademiquesAsync(new ModifierParametresAcademiquesEtablissementApiRequest(10m, 5, 900, true, false), Ct));

        Assert.Equal("Le seuil doit être compris entre 0 et 20.", seuil.Message);
        Assert.Equal("Le délai doit être un nombre entier de jours compris entre 0 et 365.", delai.Message);
        Assert.Equal("La capacité doit être un nombre entier compris entre 1 et 500.", capacite.Message);
    }

    [Fact]
    public async Task Modifier_les_reglages_sans_la_permission_est_refuse()
    {
        await PreparerAsync("eleve.consulter");

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            new ServiceEtablissementLocal().ModifierParametresAcademiquesAsync(new ModifierParametresAcademiquesEtablissementApiRequest(11m, 5, 60, true, false), Ct));

        Assert.StartsWith("Vous n'avez pas le droit de modifier les réglages académiques.", erreur.Message);
    }

    [Fact]
    public async Task Une_modification_des_reglages_est_auditee_avant_apres_et_une_sauvegarde_identique_ne_laisse_aucune_trace()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.EtablissementModifier);
        var service = new ServiceEtablissementLocal();
        var avant = await service.ObtenirEtablissementAsync(Ct);

        await service.ModifierParametresAcademiquesAsync(new ModifierParametresAcademiquesEtablissementApiRequest(12.5m, 7, 45, false, avant.GenerationMatriculeAutomatique), Ct);
        await service.ModifierParametresAcademiquesAsync(new ModifierParametresAcademiquesEtablissementApiRequest(12.5m, 7, 45, false, avant.GenerationMatriculeAutomatique), Ct);

        var audit = Assert.Single(await LireAuditAsync(etablissementId));
        Assert.Equal(ActionsAudit.Modification, audit.Action);
        Assert.Equal(ModulesAudit.Academique, audit.Module);
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Seuil"] = 12.5m, ["DelaiJustificationJours"] = 7, ["CapaciteMaxClasse"] = 45, ["BlocageBulletinSiImpaye"] = false,
                ["NoteConduiteParDefaut"] = null, ["CoefficientConduite"] = null }),
            audit.NouvellesValeurs);
        Assert.Equal(
            Json(new Dictionary<string, object?>
            {
                ["Seuil"] = avant.SeuilMoyennePassage,
                ["DelaiJustificationJours"] = avant.DelaiJustificationAbsenceJours,
                ["CapaciteMaxClasse"] = avant.CapaciteMaxClasse,
                ["BlocageBulletinSiImpaye"] = avant.BlocageBulletinSiImpaye,
                ["NoteConduiteParDefaut"] = avant.NoteConduiteParDefaut,
                ["CoefficientConduite"] = avant.CoefficientConduite,
            }),
            audit.AnciennesValeurs);
    }

    // ---------- Dépendants ----------

    [Fact]
    public async Task Le_decompte_des_dependants_d_une_annee_inclut_les_coefficients_dans_les_autres_elements()
    {
        var (etablissementId, _) = await PreparerAsync();
        var anneeId = await CreerAnneeAsync();
        var niveauId = await CreerNiveauAsync();
        await InsererClasseAsync(etablissementId, niveauId, anneeId);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var matiere = new Matiere(etablissementId, "Maths");
            contexte.Matieres.Add(matiere);
            await contexte.SaveChangesAsync(Ct);
            contexte.CoefficientsMatiere.Add(new CoefficientMatiere(etablissementId, matiere.Id, niveauId, anneeId, 3m));
            await contexte.SaveChangesAsync(Ct);
        }

        var dependants = await new ServiceDependantsLocal().PourAnneeAsync(anneeId, Ct);

        Assert.True(dependants.EstBloquant);
        Assert.Equal("1 classe et 1 autre élément (coefficients, affectations, emploi du temps, examens, stages)", dependants.Enumeration());

        var niveau = await new ServiceDependantsLocal().PourNiveauAsync(niveauId, Ct);
        Assert.Equal("1 classe et 1 coefficient de matière", niveau.Enumeration());
    }

    [Fact]
    public async Task Un_element_sans_dependant_n_est_pas_bloquant()
    {
        await PreparerAsync();
        var anneeId = await CreerAnneeAsync();

        var dependants = await new ServiceDependantsLocal().PourAnneeAsync(anneeId, Ct);

        Assert.False(dependants.EstBloquant);
        Assert.Equal(string.Empty, dependants.Enumeration());
    }
}
