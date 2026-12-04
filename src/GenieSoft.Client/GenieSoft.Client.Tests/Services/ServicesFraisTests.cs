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

/// <summary>Services locaux (SQLite) de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1) : droits contrôlés sur le poste, règles du Domaine
/// appliquées HORS LIGNE, trace d'audit dans la même sauvegarde, archivage en cascade des tarifs, renommage, restauration, secteur imposé par l'établissement.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServicesFraisTests : IDisposable
{
    public ServicesFraisTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static readonly DateTime Debut = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fin = new(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    private const string DroitAutre = "autre.module";

    private static readonly ServiceTypesFraisLocal Types = new();
    private static readonly ServicePeriodesFraisLocal Periodes = new();
    private static readonly ServiceGrillesTarifairesLocal Grilles = new();

    /// <summary>Crée un VRAI établissement et un VRAI utilisateur dans la base locale de test, pointe la configuration du poste dessus et, si des permissions
    /// sont données, ouvre la session. Aucune permission donnée = aucune session ouverte (les gardes ne s'appliquent alors pas).</summary>
    private static async Task<Guid> PreparerAsync(Secteur secteur = Secteur.Prive, params string[]? permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", secteur);
        contexte.Etablissements.Add(etablissement);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Utilisateur Test");
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        if (permissions is { Length: > 0 })
        {
            // Finances, Travail 2 : tout paramétrage des frais exige aussi frais.parametrer, que la direction et la comptabilité ont toujours.
            SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Utilisateur Test", [.. permissions, CodesPermission.FraisParametrer]);
        }

        return etablissement.Id;
    }

    /// <summary>Ouvre une session portant ces permissions, plus frais.parametrer (Finances, Travail 2), sur l'établissement déjà préparé.</summary>
    private static void OuvrirSession(params string[] permissions) =>
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Utilisateur Test", [.. permissions, CodesPermission.FraisParametrer]);

    private static async Task<List<JournalAudit>> LireAuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).ToListAsync(Ct);
    }

    /// <summary>Sérialise comme JournalAuditDecisions.Ajouter (correctif du 2026-10-17).</summary>
    private static string Json(IReadOnlyDictionary<string, object?> valeurs) => System.Text.Json.JsonSerializer.Serialize(valeurs);

    private static string JsonTarif(string type, string periode, string niveau, decimal montant) =>
        Json(new Dictionary<string, object?> { ["Type"] = type, ["Periode"] = periode, ["Niveau"] = niveau, ["Montant"] = montant });

    private static Task<Guid> CreerTypeAsync(string nom = "Scolarité", bool obligatoire = true) =>
        Types.CreerTypeFraisAsync(new CreerTypeFraisApiRequest(nom, null, Obligatoire: obligatoire, Recurrent: true, MontantDefaut: null), Ct);

    /// <summary>Les types propres à l'établissement du test : la base locale de test est partagée, un type fourni par GénieSchool inséré par un autre test y reste visible.</summary>
    private static async Task<List<TypeFraisApiDto>> TypesAsync() => (await Types.ObtenirTypesFraisAsync(Ct)).Where(t => !t.Systeme).ToList();

    private static Task<Guid> CreerPeriodeAsync(string libelle = "Annuel") =>
        Periodes.CreerPeriodeFraisAsync(new CreerPeriodeFraisApiRequest(string.Empty, libelle), Ct);

    private static Task<Guid> CreerNiveauAsync(string nom = "6ème", CycleApi cycle = CycleApi.College) =>
        new ServiceNiveauxClassesLocal().CreerNiveauClasseAsync(new CreerNiveauClasseApiRequest(nom, cycle), Ct);

    private static Task<Guid> CreerTarifAsync(Guid typeId, Guid periodeId, Guid niveauId, decimal montant = 45000m, SecteurApi secteur = SecteurApi.Prive,
        TypeEnseignementApi typeEnseignement = TypeEnseignementApi.General) =>
        Grilles.CreerGrilleTarifaireAsync(new CreerGrilleTarifaireApiRequest(typeId, periodeId, secteur, typeEnseignement, montant, niveauId), Ct);

    private static async Task ActiverTypeEnseignementAsync(Guid etablissementId, TypeEnseignement type)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.EtablissementsTypesEnseignementActifs.Add(new EtablissementTypeEnseignementActif(etablissementId, type));
        await contexte.SaveChangesAsync(Ct);
    }

    private static async Task<Guid> InsererTypeSystemeAsync()
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        // La base de test survit aux passages : réutiliser le type système, sinon ils s'accumulent jusqu'au plafond de 30 types.
        var existants = await contexte.TypesFrais.Where(t => t.Systeme && t.Code == "SCOLARITE" && !t.EstSupprime).ToListAsync(Ct);
        if (existants.Count > 0)
        {
            foreach (var doublon in existants.Skip(1)) doublon.MarquerSupprime(null, DateTime.UtcNow); // laissés par les anciens passages
            await contexte.SaveChangesAsync(Ct);
            return existants[0].Id;
        }
        var type = new TypeFrais("Frais de scolarité", "SCOLARITE", true, true, null, systeme: true, etablissementId: null);
        contexte.TypesFrais.Add(type);
        await contexte.SaveChangesAsync(Ct);
        return type.Id;
    }

    private static async Task InsererEcheancierAsync(Guid etablissementId, Guid typeId, Guid periodeId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.Echeanciers.Add(new Echeancier(etablissementId, Guid.NewGuid(), typeId, periodeId, Guid.Parse("20262027-0000-0000-0000-000000000001"), 150000m, null));
        await contexte.SaveChangesAsync(Ct);
    }

    // ---------- Types de frais ----------

    [Fact]
    public async Task Creer_un_type_sans_la_permission_est_refuse_et_rien_n_est_ecrit()
    {
        var etablissementId = await PreparerAsync(Secteur.Prive, DroitAutre);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerTypeAsync());

        Assert.Equal("Vous n'avez pas le droit de créer un type de frais. Demandez à un administrateur de le faire.", erreur.Message);
        Assert.Empty(await TypesAsync());
        Assert.Empty(await LireAuditAsync(etablissementId));
    }

    [Fact]
    public async Task Creer_un_type_ecrit_le_type_et_une_trace_d_audit_du_module_frais()
    {
        var etablissementId = await PreparerAsync(Secteur.Prive, CodesPermission.TypeFraisCreer);

        var id = await CreerTypeAsync("  Scolarité  ");

        var type = Assert.Single(await TypesAsync());
        Assert.Equal(id, type.Id);
        Assert.Equal("Scolarité", type.Nom);
        var audit = Assert.Single(await LireAuditAsync(etablissementId));
        Assert.Equal(ActionsAudit.Creation, audit.Action);
        Assert.Equal(ModulesAudit.Frais, audit.Module);
        Assert.Equal(nameof(TypeFrais), audit.TypeEntite);
        Assert.Equal(id, audit.EntiteId);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Nom"] = "Scolarité" }), audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Un_doublon_de_nom_est_refuse_sans_tenir_compte_de_la_casse_ni_des_accents()
    {
        await PreparerAsync();
        await CreerTypeAsync("Scolarité");

        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerTypeAsync("SCOLARITE"));

        Assert.Equal("Un type de frais équivalent existe déjà : « Scolarité ».", erreur.Message);
        Assert.Single(await TypesAsync());
    }

    [Fact]
    public async Task Un_nom_invalide_est_refuse_avec_le_message_du_Domaine()
    {
        await PreparerAsync();

        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerTypeAsync("<b>Cantine</b>"));

        Assert.StartsWith("Le nom du type de frais contient des caractères non autorisés.", erreur.Message);
    }

    [Fact]
    public async Task Renommer_un_type_exige_le_droit_de_creer_et_consigne_l_ancien_nom()
    {
        var etablissementId = await PreparerAsync();
        var id = await CreerTypeAsync("Scolarite");

        OuvrirSession(DroitAutre);
        var refus = await Assert.ThrowsAsync<DomainException>(() => Types.RenommerTypeFraisAsync(id, "Scolarité", Ct));
        Assert.Equal("Vous n'avez pas le droit de renommer un type de frais. Demandez à un administrateur de le faire.", refus.Message);
        Assert.Equal("Scolarite", Assert.Single(await TypesAsync()).Nom);

        OuvrirSession(CodesPermission.TypeFraisCreer);
        await Types.RenommerTypeFraisAsync(id, "Scolarité", Ct);

        Assert.Equal("Scolarité", Assert.Single(await TypesAsync()).Nom);
        var audit = Assert.Single(await LireAuditAsync(etablissementId), a => a.Action == ActionsAudit.Modification);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Nom"] = "Scolarite" }), audit.AnciennesValeurs);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Nom"] = "Scolarité" }), audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Renommer_un_type_vers_un_nom_deja_pris_est_refuse()
    {
        await PreparerAsync();
        await CreerTypeAsync("Cantine");
        var id = await CreerTypeAsync("Transport");

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Types.RenommerTypeFraisAsync(id, "cantine", Ct));

        Assert.Equal("Un type de frais équivalent existe déjà : « Cantine ».", erreur.Message);
    }

    [Fact]
    public async Task Archiver_un_type_retire_ses_tarifs_dans_la_meme_sauvegarde_et_trace_chacun()
    {
        var etablissementId = await PreparerAsync();
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();
        var niveau6 = await CreerNiveauAsync("6ème");
        var niveau5 = await CreerNiveauAsync("5ème");
        await CreerTarifAsync(typeId, periodeId, niveau6, 45000m);
        await CreerTarifAsync(typeId, periodeId, niveau5, 50000m);

        OuvrirSession(CodesPermission.TypeFraisArchiver);
        await Types.ArchiverTypeFraisAsync(typeId, Ct);

        Assert.True(Assert.Single(await TypesAsync()).EstArchive);
        Assert.Empty(await Grilles.ObtenirGrillesTarifairesAsync(Ct));
        var audit = await LireAuditAsync(etablissementId);
        Assert.Equal(2, audit.Count(a => a.Action == ActionsAudit.Archivage && a.TypeEntite == nameof(GrilleTarifaire)));
        var tarifAttendu = JsonTarif("Scolarité", "Annuel", "6ème", 45000m);
        Assert.Contains(audit, a => a.TypeEntite == nameof(GrilleTarifaire) && a.AnciennesValeurs == tarifAttendu);
        var archivage = Assert.Single(audit, a => a.Action == ActionsAudit.Archivage && a.TypeEntite == nameof(TypeFrais));
        Assert.Equal(Json(new Dictionary<string, object?> { ["Nom"] = "Scolarité" }), archivage.AnciennesValeurs);
        Assert.Equal(Json(new Dictionary<string, object?> { ["TarifsRetires"] = 2 }), archivage.NouvellesValeurs);
    }

    [Fact]
    public async Task Archiver_un_type_sans_la_permission_est_refuse_et_ses_tarifs_restent()
    {
        await PreparerAsync();
        var typeId = await CreerTypeAsync();
        await CreerTarifAsync(typeId, await CreerPeriodeAsync(), await CreerNiveauAsync());

        OuvrirSession(CodesPermission.TypeFraisCreer);
        var erreur = await Assert.ThrowsAsync<DomainException>(() => Types.ArchiverTypeFraisAsync(typeId, Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver un type de frais. Demandez à un administrateur de le faire.", erreur.Message);
        Assert.False(Assert.Single(await TypesAsync()).EstArchive);
        Assert.Single(await Grilles.ObtenirGrillesTarifairesAsync(Ct));
    }

    [Fact]
    public async Task Restaurer_un_type_le_rend_disponible_sans_lui_rendre_ses_tarifs()
    {
        var etablissementId = await PreparerAsync();
        var typeId = await CreerTypeAsync();
        await CreerTarifAsync(typeId, await CreerPeriodeAsync(), await CreerNiveauAsync());
        await Types.ArchiverTypeFraisAsync(typeId, Ct);

        OuvrirSession(CodesPermission.TypeFraisArchiver);
        await Types.RestaurerTypeFraisAsync(typeId, Ct);

        Assert.False(Assert.Single(await TypesAsync()).EstArchive);
        Assert.Empty(await Grilles.ObtenirGrillesTarifairesAsync(Ct));
        var audit = Assert.Single(await LireAuditAsync(etablissementId), a => a.Action == ActionsAudit.Restauration);
        Assert.Equal(nameof(TypeFrais), audit.TypeEntite);
    }

    [Fact]
    public async Task Restaurer_un_type_est_refuse_si_un_type_equivalent_est_actif_entre_temps()
    {
        await PreparerAsync();
        var ancien = await CreerTypeAsync("Cantine");
        await Types.ArchiverTypeFraisAsync(ancien, Ct);
        await CreerTypeAsync("Cantine");

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Types.RestaurerTypeFraisAsync(ancien, Ct));

        Assert.Equal("« Cantine » ne peut pas être restauré. Un type de frais équivalent existe déjà : « Cantine ».", erreur.Message);
    }

    [Fact]
    public async Task Un_type_fourni_par_GenieSoft_ne_s_archive_ni_ne_se_renomme()
    {
        await PreparerAsync();
        var systeme = await InsererTypeSystemeAsync();

        var archivage = await Assert.ThrowsAsync<DomainException>(() => Types.ArchiverTypeFraisAsync(systeme, Ct));
        var renommage = await Assert.ThrowsAsync<DomainException>(() => Types.RenommerTypeFraisAsync(systeme, "Autre", Ct));

        Assert.Equal("« Frais de scolarité » est un type de frais fourni par GénieSchool et ne peut pas être archivé.", archivage.Message);
        Assert.Equal("« Frais de scolarité » est un type de frais fourni par GénieSchool et ne peut pas être renommé.", renommage.Message);
    }

    // ---------- Périodes de frais ----------

    [Fact]
    public async Task Une_periode_recoit_un_code_derive_de_son_nom_et_unique()
    {
        await PreparerAsync();
        var premiere = await CreerPeriodeAsync("Trimestre 1");
        await Periodes.ArchiverPeriodeFraisAsync(premiere, Ct);
        await CreerPeriodeAsync("Trimestre 1");

        var codes = (await Periodes.ObtenirPeriodesFraisAsync(Ct)).Select(p => p.Code).OrderBy(c => c).ToList();

        Assert.Equal(["TRIMESTRE_1", "TRIMESTRE_1_2"], codes);
    }

    [Fact]
    public async Task Renommer_une_periode_change_le_libelle_mais_jamais_le_code()
    {
        var etablissementId = await PreparerAsync();
        var id = await CreerPeriodeAsync("Trimestre un");

        OuvrirSession(CodesPermission.PeriodeFraisCreer);
        await Periodes.RenommerPeriodeFraisAsync(id, "Trimestre 1", Ct);

        var periode = Assert.Single(await Periodes.ObtenirPeriodesFraisAsync(Ct));
        Assert.Equal("Trimestre 1", periode.Libelle);
        Assert.Equal("TRIMESTRE_UN", periode.Code);
        var audit = Assert.Single(await LireAuditAsync(etablissementId), a => a.Action == ActionsAudit.Modification);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Libelle"] = "Trimestre un" }), audit.AnciennesValeurs);
    }

    [Fact]
    public async Task Archiver_une_periode_retire_ses_tarifs_puis_la_restauration_ne_les_rend_pas()
    {
        await PreparerAsync();
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();
        await CreerTarifAsync(typeId, periodeId, await CreerNiveauAsync());

        await Periodes.ArchiverPeriodeFraisAsync(periodeId, Ct);
        Assert.True(Assert.Single(await Periodes.ObtenirPeriodesFraisAsync(Ct)).EstArchive);
        Assert.Empty(await Grilles.ObtenirGrillesTarifairesAsync(Ct));

        await Periodes.RestaurerPeriodeFraisAsync(periodeId, Ct);
        Assert.False(Assert.Single(await Periodes.ObtenirPeriodesFraisAsync(Ct)).EstArchive);
        Assert.Empty(await Grilles.ObtenirGrillesTarifairesAsync(Ct));
    }

    [Fact]
    public async Task Les_droits_d_une_periode_sont_controles_sur_le_poste()
    {
        await PreparerAsync(Secteur.Prive, DroitAutre);

        var creation = await Assert.ThrowsAsync<DomainException>(() => CreerPeriodeAsync());

        Assert.Equal("Vous n'avez pas le droit de créer une période de frais. Demandez à un administrateur de le faire.", creation.Message);
    }

    // ---------- Tarifs ----------

    [Fact]
    public async Task Un_tarif_sans_niveau_est_refuse()
    {
        await PreparerAsync();
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Grilles.CreerGrilleTarifaireAsync(
            new CreerGrilleTarifaireApiRequest(typeId, periodeId, SecteurApi.Prive, TypeEnseignementApi.General, 45000m, null), Ct));

        Assert.Equal("Choisissez le niveau de classe concerné par ce tarif.", erreur.Message);
        Assert.Empty(await Grilles.ObtenirGrillesTarifairesAsync(Ct));
    }

    [Fact]
    public async Task Le_secteur_choisi_est_ignore_au_profit_de_celui_de_l_etablissement()
    {
        await PreparerAsync(Secteur.Prive);
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();
        var niveauId = await CreerNiveauAsync();

        // L'ancien formulaire cochait « Public » par défaut : dans un établissement privé, ce tarif ne s'appliquait à aucune classe.
        await CreerTarifAsync(typeId, periodeId, niveauId, secteur: SecteurApi.Public);

        Assert.Equal(SecteurApi.Prive, Assert.Single(await Grilles.ObtenirGrillesTarifairesAsync(Ct)).Secteur);
    }

    [Fact]
    public async Task Un_tarif_cree_avec_le_mauvais_secteur_s_applique_bien_a_la_classe_du_niveau()
    {
        var etablissementId = await PreparerAsync(Secteur.Prive);
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();
        var niveauId = await CreerNiveauAsync();
        var anneeId = await new ServiceAnneesScolairesLocal().CreerAnneeScolaireAsync(new CreerAnneeScolaireApiRequest("2026-2027", Debut, Fin), Ct);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            contexte.Classes.Add(new Classe(etablissementId, "6ème A", niveauId, anneeId, Cycle.College, TypeEnseignement.General, null));
            await contexte.SaveChangesAsync(Ct);
        }

        await CreerTarifAsync(typeId, periodeId, niveauId, 45000m, secteur: SecteurApi.Public);

        Guid classeId;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            classeId = (await contexte.Classes.AsNoTracking().SingleAsync(c => c.EtablissementId == etablissementId, Ct)).Id;
        }

        Assert.Equal(45000m, await Grilles.ResoudreMontantSuggereAsync(typeId, periodeId, classeId, Ct));
    }

    [Fact]
    public async Task Un_type_d_enseignement_non_active_est_refuse_mais_tout_passe_tant_qu_aucun_n_est_active()
    {
        var etablissementId = await PreparerAsync();
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();
        var niveauId = await CreerNiveauAsync();

        // Aucun type activé : l'établissement n'a rien configuré, rien n'est refusé.
        await CreerTarifAsync(typeId, periodeId, niveauId, typeEnseignement: TypeEnseignementApi.Professionnel);

        await ActiverTypeEnseignementAsync(etablissementId, TypeEnseignement.General);
        var autreNiveau = await CreerNiveauAsync("5ème");
        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerTarifAsync(typeId, periodeId, autreNiveau, typeEnseignement: TypeEnseignementApi.Professionnel));
        await CreerTarifAsync(typeId, periodeId, autreNiveau, typeEnseignement: TypeEnseignementApi.General);

        Assert.Equal("Ce type d'enseignement n'est pas activé pour votre établissement. Il se choisit dans Paramètres > Identité.", erreur.Message);
    }

    [Fact]
    public async Task Un_doublon_de_tarif_est_refuse_avec_un_message_qui_nomme_le_niveau()
    {
        await PreparerAsync();
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();
        var niveauId = await CreerNiveauAsync("6ème");
        await CreerTarifAsync(typeId, periodeId, niveauId);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerTarifAsync(typeId, periodeId, niveauId, 99000m));

        Assert.Equal("Un tarif existe déjà pour 6ème, « Scolarité » et « Annuel ». Modifiez son montant au lieu d'en créer un second.", erreur.Message);
        Assert.Single(await Grilles.ObtenirGrillesTarifairesAsync(Ct));
    }

    [Theory]
    [InlineData(0, "Le montant doit être supérieur à 0 FCFA.")]
    [InlineData(-5, "Le montant doit être supérieur à 0 FCFA.")]
    [InlineData(12345.5, "Le montant s'exprime en FCFA entiers, sans centimes (ex. 45 000).")]
    public async Task Un_montant_hors_regles_est_refuse_a_la_creation(double montant, string attendu)
    {
        await PreparerAsync();
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();
        var niveauId = await CreerNiveauAsync();

        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerTarifAsync(typeId, periodeId, niveauId, (decimal)montant));

        Assert.Equal(attendu, erreur.Message);
    }

    [Fact]
    public async Task Un_tarif_sur_un_type_archive_est_refuse()
    {
        await PreparerAsync();
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();
        var niveauId = await CreerNiveauAsync();
        await Types.ArchiverTypeFraisAsync(typeId, Ct);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => CreerTarifAsync(typeId, periodeId, niveauId));

        Assert.Equal("« Scolarité » a été archivé et ne peut plus être utilisé.", erreur.Message);
    }

    [Fact]
    public async Task Creer_un_tarif_trace_le_type_la_periode_le_niveau_et_le_montant()
    {
        var etablissementId = await PreparerAsync();
        var typeId = await CreerTypeAsync();
        var periodeId = await CreerPeriodeAsync();
        var niveauId = await CreerNiveauAsync("6ème");
        OuvrirSession(CodesPermission.GrilleTarifaireCreer);

        var id = await CreerTarifAsync(typeId, periodeId, niveauId, 45000m);

        var audit = Assert.Single(await LireAuditAsync(etablissementId), a => a.TypeEntite == nameof(GrilleTarifaire));
        Assert.Equal(ActionsAudit.Creation, audit.Action);
        Assert.Equal(ModulesAudit.Frais, audit.Module);
        Assert.Equal(id, audit.EntiteId);
        Assert.Equal(JsonTarif("Scolarité", "Annuel", "6ème", 45000m), audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Modifier_un_tarif_consigne_l_ancien_et_le_nouveau_montant_et_exige_le_droit()
    {
        var etablissementId = await PreparerAsync();
        var grilleId = await CreerTarifAsync(await CreerTypeAsync(obligatoire: false), await CreerPeriodeAsync(), await CreerNiveauAsync("6ème"), 45000m);

        OuvrirSession(DroitAutre);
        var refus = await Assert.ThrowsAsync<DomainException>(() => Grilles.ModifierGrilleTarifaireAsync(grilleId, new ModifierGrilleTarifaireApiRequest(50000m), Ct));
        Assert.Equal("Vous n'avez pas le droit de modifier un tarif. Demandez à un administrateur de le faire.", refus.Message);
        Assert.Equal(45000m, Assert.Single(await Grilles.ObtenirGrillesTarifairesAsync(Ct)).Montant);

        OuvrirSession(CodesPermission.GrilleTarifaireModifier);
        await Grilles.ModifierGrilleTarifaireAsync(grilleId, new ModifierGrilleTarifaireApiRequest(50000m), Ct);

        Assert.Equal(50000m, Assert.Single(await Grilles.ObtenirGrillesTarifairesAsync(Ct)).Montant);
        var audit = Assert.Single(await LireAuditAsync(etablissementId), a => a.Action == ActionsAudit.Modification);
        Assert.Equal(JsonTarif("Scolarité", "Annuel", "6ème", 45000m), audit.AnciennesValeurs);
        Assert.Equal(JsonTarif("Scolarité", "Annuel", "6ème", 50000m), audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Enregistrer_le_meme_montant_ne_change_rien_et_ne_trace_rien()
    {
        var etablissementId = await PreparerAsync();
        var grilleId = await CreerTarifAsync(await CreerTypeAsync(), await CreerPeriodeAsync(), await CreerNiveauAsync(), 45000m);
        OuvrirSession(CodesPermission.GrilleTarifaireModifier);

        await Grilles.ModifierGrilleTarifaireAsync(grilleId, new ModifierGrilleTarifaireApiRequest(45000m), Ct);

        Assert.DoesNotContain(await LireAuditAsync(etablissementId), a => a.Action == ActionsAudit.Modification);
    }

    [Fact]
    public async Task Un_montant_hors_regles_est_refuse_a_la_modification()
    {
        await PreparerAsync();
        var grilleId = await CreerTarifAsync(await CreerTypeAsync(), await CreerPeriodeAsync(), await CreerNiveauAsync(), 45000m);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Grilles.ModifierGrilleTarifaireAsync(grilleId, new ModifierGrilleTarifaireApiRequest(10_000_001m), Ct));

        Assert.StartsWith("Le montant ne peut pas dépasser", erreur.Message);
        Assert.Equal(45000m, Assert.Single(await Grilles.ObtenirGrillesTarifairesAsync(Ct)).Montant);
    }

    [Fact]
    public async Task Retirer_un_tarif_le_retire_de_la_liste_et_consigne_son_montant()
    {
        var etablissementId = await PreparerAsync();
        var grilleId = await CreerTarifAsync(await CreerTypeAsync(obligatoire: false), await CreerPeriodeAsync(), await CreerNiveauAsync("6ème"), 45000m);

        OuvrirSession(DroitAutre);
        var refus = await Assert.ThrowsAsync<DomainException>(() => Grilles.ArchiverGrilleTarifaireAsync(grilleId, Ct));
        Assert.Equal("Vous n'avez pas le droit de retirer un tarif. Demandez à un administrateur de le faire.", refus.Message);

        OuvrirSession(CodesPermission.GrilleTarifaireArchiver);
        await Grilles.ArchiverGrilleTarifaireAsync(grilleId, Ct);

        Assert.Empty(await Grilles.ObtenirGrillesTarifairesAsync(Ct));
        var audit = Assert.Single(await LireAuditAsync(etablissementId), a => a.Action == ActionsAudit.Archivage);
        Assert.Equal(JsonTarif("Scolarité", "Annuel", "6ème", 45000m), audit.AnciennesValeurs);
    }

    // ---------- Ce qui se rattache à un type ou à une période ----------

    [Fact]
    public async Task Les_usages_comptent_les_tarifs_et_les_echeanciers_d_un_type_et_d_une_periode()
    {
        var etablissementId = await PreparerAsync();
        var typeId = await CreerTypeAsync();
        var autreType = await CreerTypeAsync("Cantine");
        var periodeId = await CreerPeriodeAsync();
        var niveau6 = await CreerNiveauAsync("6ème");
        var niveau5 = await CreerNiveauAsync("5ème");
        await CreerTarifAsync(typeId, periodeId, niveau6);
        await CreerTarifAsync(typeId, periodeId, niveau5);
        await InsererEcheancierAsync(etablissementId, typeId, periodeId);
        var dependants = new ServiceDependantsLocal();

        var type = await dependants.PourTypeFraisAsync(typeId, Ct);
        var periode = await dependants.PourPeriodeFraisAsync(periodeId, Ct);
        var inutilise = await dependants.PourTypeFraisAsync(autreType, Ct);
        var tousLesTypes = await dependants.UsagesTypesFraisAsync(Ct);
        var toutesLesPeriodes = await dependants.UsagesPeriodesFraisAsync(Ct);

        Assert.Equal(new DependantsFrais(2, 1), type);
        Assert.Equal("2 tarifs et 1 échéancier", type.Enumeration());
        Assert.Equal(new DependantsFrais(2, 1), periode);
        Assert.True(inutilise.EstInutilise);
        Assert.Equal("Jamais utilisé", inutilise.UsageCourt);
        Assert.Equal(new DependantsFrais(2, 1), tousLesTypes[typeId]);
        Assert.False(tousLesTypes.ContainsKey(autreType));
        Assert.Equal(new DependantsFrais(2, 1), toutesLesPeriodes[periodeId]);
    }

    [Fact]
    public async Task Les_usages_ignorent_les_tarifs_archives_et_ceux_d_un_autre_etablissement()
    {
        await PreparerAsync();
        var typeId = await CreerTypeAsync(obligatoire: false);
        var periodeId = await CreerPeriodeAsync();
        var grilleId = await CreerTarifAsync(typeId, periodeId, await CreerNiveauAsync());
        await Grilles.ArchiverGrilleTarifaireAsync(grilleId, Ct);

        Assert.True((await new ServiceDependantsLocal().PourTypeFraisAsync(typeId, Ct)).EstInutilise);

        await PreparerAsync();
        Assert.Empty(await new ServiceDependantsLocal().UsagesTypesFraisAsync(Ct));
    }

    // ---------- Payé à chaque période / une seule fois par an ----------

    [Fact]
    public async Task Changer_la_recurrence_d_un_type_l_enregistre_avec_une_trace_d_audit()
    {
        var etablissementId = await PreparerAsync();
        var id = await CreerTypeAsync("Inscription");

        OuvrirSession(CodesPermission.TypeFraisCreer);
        await Types.DefinirRecurrenceTypeFraisAsync(id, false, Ct);

        Assert.False(Assert.Single(await TypesAsync()).Recurrent);
        var audit = Assert.Single(await LireAuditAsync(etablissementId), a => a.Action == ActionsAudit.Modification);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Recurrent"] = true }), audit.AnciennesValeurs);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Recurrent"] = false }), audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Un_type_annuel_ne_s_assigne_qu_une_fois_par_eleve()
    {
        await PreparerAsync();
        var (active, _) = await CreerAnneesActiveEtSuivanteAsync();
        var typeId = await Types.CreerTypeFraisAsync(new CreerTypeFraisApiRequest("Inscription", null, true, Recurrent: false, null), Ct);
        var annuel = await CreerPeriodeAsync("Annuel");
        var trimestre = await CreerPeriodeAsync("Trimestre 1");
        var echeanciers = new ServiceEcheanciersLocal();
        var eleveId = Guid.NewGuid();

        var deux = await Assert.ThrowsAsync<DomainException>(() => echeanciers.CreerEcheanciersAsync(new CreerEcheanciersApiRequest(
            eleveId, typeId, 25000m, [new PeriodeEcheanceApiRequest(annuel, null), new PeriodeEcheanceApiRequest(trimestre, null)]), Ct));
        Assert.Contains("une seule fois par an", deux.Message);

        await echeanciers.CreerEcheanciersAsync(new CreerEcheanciersApiRequest(eleveId, typeId, 25000m, [new PeriodeEcheanceApiRequest(annuel, null)]), Ct);

        var doublon = await Assert.ThrowsAsync<DomainException>(() => echeanciers.CreerEcheanciersAsync(new CreerEcheanciersApiRequest(
            eleveId, typeId, 25000m, [new PeriodeEcheanceApiRequest(trimestre, null)]), Ct));
        Assert.Contains("déjà un échéancier « Inscription »", doublon.Message);
        var cree = Assert.Single((await echeanciers.ObtenirEcheanciersAsync(Ct)).Where(e => e.EleveId == eleveId));
        Assert.Equal(active, cree.AnneeScolaireId); // l'assignation renseigne l'année active
    }

    /// <summary>Deux années sans chevauchement : l'active (elle couvre aujourd'hui) et la suivante.</summary>
    private static async Task<(Guid Active, Guid Suivante)> CreerAnneesActiveEtSuivanteAsync()
    {
        var annees = new ServiceAnneesScolairesLocal();
        var aujourdHui = DateTime.UtcNow.Date;
        var active = await annees.CreerAnneeScolaireAsync(new CreerAnneeScolaireApiRequest("Active", aujourdHui.AddDays(-60), aujourdHui.AddDays(200)), Ct);
        var suivante = await annees.CreerAnneeScolaireAsync(new CreerAnneeScolaireApiRequest("Suivante", aujourdHui.AddDays(215), aujourdHui.AddDays(480)), Ct);
        return (active, suivante);
    }

    /// <summary>RAPPORT.md §153 : à la rentrée suivante, le même frais annuel et la même période se réassignent (doublons comptés par année).</summary>
    [Fact]
    public async Task L_annee_suivante_accepte_le_meme_frais_annuel_et_la_meme_periode()
    {
        await PreparerAsync();
        var (_, suivante) = await CreerAnneesActiveEtSuivanteAsync();
        var inscription = await Types.CreerTypeFraisAsync(new CreerTypeFraisApiRequest("Inscription", null, true, Recurrent: false, null), Ct);
        var scolarite = await CreerTypeAsync();
        var annuel = await CreerPeriodeAsync("Annuel");
        var t1 = await CreerPeriodeAsync("Trimestre 1");
        var echeanciers = new ServiceEcheanciersLocal();
        var eleveId = Guid.NewGuid();

        await echeanciers.CreerEcheanciersAsync(new CreerEcheanciersApiRequest(eleveId, inscription, 25000m, [new PeriodeEcheanceApiRequest(annuel, null)]), Ct);
        await echeanciers.CreerEcheancierAsync(new CreerEcheancierApiRequest(eleveId, scolarite, t1, 50000m, null), Ct);
        await Assert.ThrowsAsync<DomainException>(() => echeanciers.CreerEcheancierAsync(new CreerEcheancierApiRequest(eleveId, scolarite, t1, 50000m, null), Ct));

        await echeanciers.CreerEcheanciersAsync(new CreerEcheanciersApiRequest(
            eleveId, inscription, 25000m, [new PeriodeEcheanceApiRequest(annuel, null)], AnneeScolaireId: suivante), Ct);
        await echeanciers.CreerEcheancierAsync(new CreerEcheancierApiRequest(eleveId, scolarite, t1, 50000m, null, AnneeScolaireId: suivante), Ct);

        Assert.Equal(4, (await echeanciers.ObtenirEcheanciersAsync(Ct)).Count(e => e.EleveId == eleveId));
    }
}
