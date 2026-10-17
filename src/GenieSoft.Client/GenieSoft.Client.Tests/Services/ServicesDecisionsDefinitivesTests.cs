using System;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Couvre le contrôle de droits côté poste et la trace d'audit des décisions définitives (RAPPORT.md §93, S2/S3/S4) sur
/// les trois services locaux : cycles, types d'enseignement et identité (numéro d'agrément). Utilise la base locale de test.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServicesDecisionsDefinitivesTests : IDisposable
{
    public ServicesDecisionsDefinitivesTests() => SessionUtilisateur.Fermer();

    /// <summary>La session est un état statique partagé : on la referme après chaque test pour ne rien laisser aux suivants.</summary>
    public void Dispose() => SessionUtilisateur.Fermer();

    /// <summary>Crée un VRAI établissement et un VRAI utilisateur dans la base locale de test (les clés étrangères du modèle
    /// local l'exigent : le journal d'audit référence l'un et l'autre), pointe la configuration du poste dessus et, si des
    /// permissions sont données, ouvre la session de cet utilisateur. <c>null</c> = aucune session ouverte.</summary>
    private static async Task<(Guid EtablissementId, Guid UtilisateurId)> PreparerAsync(params string[]? permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Utilisateur Test");
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        if (permissions is not null)
        {
            SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Utilisateur Test", permissions);
        }

        return (etablissement.Id, utilisateur.Id);
    }

    private static async Task<List<JournalAudit>> LireAuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).ToListAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Sérialise comme JournalAuditDecisions.Ajouter (correctif du 2026-10-17).</summary>
    private static string Json(IReadOnlyDictionary<string, object?> valeurs) => System.Text.Json.JsonSerializer.Serialize(valeurs);

    // ---------- Cycles ----------

    [Fact]
    public async Task Un_cycle_ne_peut_pas_etre_active_sans_la_permission_et_rien_n_est_ecrit()
    {
        var (etablissementId, _) = await PreparerAsync("eleve.consulter");
        var service = new ServiceEtablissementsCyclesActifsLocal();

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            service.ActiverCycleAsync(new ActiverCycleApiRequest(CycleApi.College), TestContext.Current.CancellationToken));

        Assert.Equal("Seul un administrateur peut activer un cycle. Demandez-lui de le faire.", erreur.Message);
        Assert.Empty(await service.ObtenirCyclesActifsAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await LireAuditAsync(etablissementId));
    }

    [Fact]
    public async Task Un_cycle_active_par_un_administrateur_laisse_une_trace_d_audit_dans_la_meme_sauvegarde()
    {
        var (etablissementId, utilisateurId) = await PreparerAsync(CodesPermission.EtablissementCycleCreer);
        var service = new ServiceEtablissementsCyclesActifsLocal();

        var id = await service.ActiverCycleAsync(new ActiverCycleApiRequest(CycleApi.Lycee), TestContext.Current.CancellationToken);

        var cycle = Assert.Single(await service.ObtenirCyclesActifsAsync(TestContext.Current.CancellationToken));
        Assert.Equal(id, cycle.Id);
        var audit = Assert.Single(await LireAuditAsync(etablissementId));
        Assert.Equal(ActionsAudit.ActivationCycle, audit.Action);
        Assert.Equal(ModulesAudit.Etablissement, audit.Module);
        Assert.Equal(nameof(EtablissementCycleActif), audit.TypeEntite);
        Assert.Equal(id, audit.EntiteId);
        Assert.Equal(utilisateurId, audit.UtilisateurId);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Cycle"] = "Lycee" }), audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Sans_session_ouverte_l_activation_reste_possible_mais_aucune_trace_d_audit_n_est_ecrite_faute_d_utilisateur()
    {
        var (etablissementId, _) = await PreparerAsync(null);
        var service = new ServiceEtablissementsCyclesActifsLocal();

        await service.ActiverCycleAsync(new ActiverCycleApiRequest(CycleApi.Primaire), TestContext.Current.CancellationToken);

        Assert.Single(await service.ObtenirCyclesActifsAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await LireAuditAsync(etablissementId));
    }

    [Fact]
    public async Task Reactiver_un_cycle_deja_actif_reste_idempotent_et_n_ajoute_pas_de_doublon()
    {
        await PreparerAsync(CodesPermission.EtablissementCycleCreer);
        var service = new ServiceEtablissementsCyclesActifsLocal();

        var premier = await service.ActiverCycleAsync(new ActiverCycleApiRequest(CycleApi.College), TestContext.Current.CancellationToken);
        var second = await service.ActiverCycleAsync(new ActiverCycleApiRequest(CycleApi.College), TestContext.Current.CancellationToken);

        Assert.Equal(premier, second);
        Assert.Single(await service.ObtenirCyclesActifsAsync(TestContext.Current.CancellationToken));
    }

    // ---------- Types d'enseignement ----------

    [Fact]
    public async Task Un_type_d_enseignement_ne_peut_pas_etre_active_sans_la_permission()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.EtablissementCycleCreer); // permission des cycles, pas celle des types
        var service = new ServiceEtablissementTypesEnseignementLocal();

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            service.ActiverTypeEnseignementAsync(new ActiverTypeEnseignementApiRequest(TypeEnseignementApi.Professionnel), TestContext.Current.CancellationToken));

        Assert.Equal("Seul un administrateur peut activer un type d'enseignement. Demandez-lui de le faire.", erreur.Message);
        Assert.Empty(await service.ObtenirTypesEnseignementActifsAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await LireAuditAsync(etablissementId));
    }

    [Fact]
    public async Task Un_type_active_par_un_administrateur_laisse_une_trace_d_audit()
    {
        var (etablissementId, utilisateurId) = await PreparerAsync(CodesPermission.EtablissementTypeEnseignementCreer);
        var service = new ServiceEtablissementTypesEnseignementLocal();

        var id = await service.ActiverTypeEnseignementAsync(new ActiverTypeEnseignementApiRequest(TypeEnseignementApi.Professionnel), TestContext.Current.CancellationToken);

        var audit = Assert.Single(await LireAuditAsync(etablissementId));
        Assert.Equal(ActionsAudit.ActivationTypeEnseignement, audit.Action);
        Assert.Equal(nameof(EtablissementTypeEnseignementActif), audit.TypeEntite);
        Assert.Equal(id, audit.EntiteId);
        Assert.Equal(utilisateurId, audit.UtilisateurId);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Type"] = "Professionnel" }), audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Un_type_deja_active_est_refuse_et_ne_laisse_aucune_seconde_trace()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.EtablissementTypeEnseignementCreer);
        var service = new ServiceEtablissementTypesEnseignementLocal();
        await service.ActiverTypeEnseignementAsync(new ActiverTypeEnseignementApiRequest(TypeEnseignementApi.General), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.ActiverTypeEnseignementAsync(new ActiverTypeEnseignementApiRequest(TypeEnseignementApi.General), TestContext.Current.CancellationToken));

        Assert.Single(await LireAuditAsync(etablissementId));
    }

    // ---------- Identité et numéro d'agrément ----------

    private static ModifierIdentiteEtablissementApiRequest Identite(string? agrement, string ville = "Niamey") =>
        new("École de Test", ville, "Niamey", null, null, null, null, null, agrement);

    [Fact]
    public async Task Modifier_l_identite_exige_la_permission_de_modification()
    {
        var (etablissementId, _) = await PreparerAsync("eleve.consulter");
        var service = new ServiceEtablissementLocal();

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            service.ModifierIdentiteAsync(Identite(null, "Zinder"), TestContext.Current.CancellationToken));

        Assert.Equal("Seul un administrateur peut modifier les informations de l'établissement. Demandez-lui de le faire.", erreur.Message);
        Assert.NotEqual("Zinder", (await service.ObtenirEtablissementAsync(TestContext.Current.CancellationToken)).Ville);
        Assert.Empty(await LireAuditAsync(etablissementId));
    }

    [Fact]
    public async Task La_premiere_definition_du_numero_d_agrement_est_tracee_dans_le_journal_d_audit()
    {
        var (etablissementId, utilisateurId) = await PreparerAsync(CodesPermission.EtablissementModifier);
        var service = new ServiceEtablissementLocal();

        await service.ModifierIdentiteAsync(Identite("MEP/A-2019-00214"), TestContext.Current.CancellationToken);

        Assert.Equal("MEP/A-2019-00214", (await service.ObtenirEtablissementAsync(TestContext.Current.CancellationToken)).NumeroAgrement);
        var audit = Assert.Single(await LireAuditAsync(etablissementId));
        Assert.Equal(ActionsAudit.DefinitionNumeroAgrement, audit.Action);
        Assert.Equal(nameof(Etablissement), audit.TypeEntite);
        Assert.Equal(etablissementId, audit.EntiteId);
        Assert.Equal(utilisateurId, audit.UtilisateurId);
        Assert.Equal(Json(new Dictionary<string, object?> { ["NumeroAgrement"] = "MEP/A-2019-00214" }), audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Une_modification_ordinaire_de_l_identite_ne_laisse_aucune_trace_d_audit()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.EtablissementModifier);
        var service = new ServiceEtablissementLocal();

        await service.ModifierIdentiteAsync(Identite(null, "Maradi"), TestContext.Current.CancellationToken);

        Assert.Equal("Maradi", (await service.ObtenirEtablissementAsync(TestContext.Current.CancellationToken)).Ville);
        Assert.Empty(await LireAuditAsync(etablissementId));
    }

    [Fact]
    public async Task Renvoyer_le_meme_agrement_apres_sa_definition_ne_cree_pas_de_seconde_trace()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.EtablissementModifier);
        var service = new ServiceEtablissementLocal();
        await service.ModifierIdentiteAsync(Identite("AG-1"), TestContext.Current.CancellationToken);

        await service.ModifierIdentiteAsync(Identite("AG-1", "Maradi"), TestContext.Current.CancellationToken);

        Assert.Single(await LireAuditAsync(etablissementId));
    }

    [Fact]
    public async Task Le_domaine_refuse_toujours_de_changer_un_agrement_deja_defini()
    {
        await PreparerAsync(CodesPermission.EtablissementModifier);
        var service = new ServiceEtablissementLocal();
        await service.ModifierIdentiteAsync(Identite("AG-1"), TestContext.Current.CancellationToken);

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            service.ModifierIdentiteAsync(Identite("AG-2"), TestContext.Current.CancellationToken));

        Assert.Equal("Le numéro d'agrément est déjà défini et ne peut plus être modifié.", erreur.Message);
        Assert.Equal("AG-1", (await service.ObtenirEtablissementAsync(TestContext.Current.CancellationToken)).NumeroAgrement);
    }

    // ---------- Gardes ----------

    [Fact]
    public void Le_garde_de_droits_ne_s_applique_que_si_une_session_est_ouverte()
    {
        SessionUtilisateur.Fermer();
        Assert.True(GardeDroits.Autorise(CodesPermission.EtablissementModifier));
        GardeDroits.Exiger(CodesPermission.EtablissementModifier, "refus"); // ne lève pas

        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "U", ["autre.permission"]);
        Assert.False(GardeDroits.Autorise(CodesPermission.EtablissementModifier));
        var erreur = Assert.Throws<DomainException>(() => GardeDroits.Exiger(CodesPermission.EtablissementModifier, "refus"));
        Assert.Equal("refus", erreur.Message);

        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "U", [CodesPermission.EtablissementModifier]);
        Assert.True(GardeDroits.Autorise(CodesPermission.EtablissementModifier));
    }

    [Fact]
    public void APermission_est_faux_sans_session_et_vrai_seulement_pour_une_permission_accordee()
    {
        SessionUtilisateur.Fermer();
        Assert.False(SessionUtilisateur.APermission(CodesPermission.EtablissementModifier));

        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "U", [CodesPermission.EtablissementModifier]);
        Assert.True(SessionUtilisateur.APermission(CodesPermission.EtablissementModifier));
        Assert.False(SessionUtilisateur.APermission(CodesPermission.EtablissementCycleCreer));
    }
}
