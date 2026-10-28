using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.JournalAudit;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Service local des élèves (RAPPORT.md §106) : droits contrôlés SUR LE POSTE (avant, tout utilisateur connecté pouvait archiver, réactiver ou modifier ; seul le serveur refusait, à la synchronisation),
/// trace lisible dans le Journal d'audit (noms, jamais d'identifiants ; pour une modification, seulement les NOMS des champs changés, jamais leurs valeurs), adresse enregistrée, lien tuteur sans doublon.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceElevesLocalDroitsEtAuditTests : IDisposable
{
    public ServiceElevesLocalDroitsEtAuditTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceElevesLocal Service = new();

    private sealed record Poste(Guid EtablissementId, Guid UtilisateurId, Guid EleveId, Guid StatutActifId, Guid StatutTransfereId, Guid StatutAbandonId);

    private static async Task<Poste> PreparerAsync(string[]? permissions = null, bool ouvrirSession = true)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var actif = new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, etablissement.Id, true);
        var transfere = new StatutEleve($"T{Guid.NewGuid():N}"[..10], "Transféré", false, etablissement.Id, false);
        var abandon = new StatutEleve($"B{Guid.NewGuid():N}"[..10], "Abandon", false, etablissement.Id, false);
        contexte.StatutsEleves.AddRange(actif, transfere, abandon);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher("Secret-1234567"), "Mariama Issa");
        contexte.Utilisateurs.Add(utilisateur);
        var eleve = new Eleve(etablissement.Id, $"M{Guid.NewGuid():N}"[..10], "Awa", "Kader", new DateTime(2012, 4, 9), actif.Id, "Féminin", "Niamey", null, null, "Quartier Boukoki, Niamey");
        contexte.Eleves.Add(eleve);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        if (ouvrirSession)
        {
            SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Mariama Issa", permissions ?? []);
        }

        return new Poste(etablissement.Id, utilisateur.Id, eleve.Id, actif.Id, transfere.Id, abandon.Id);
    }

    private static async Task<List<JournalAudit>> AuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).OrderBy(a => a.Horodatage).ToListAsync(Ct);
    }

    private static async Task<Eleve> LireAsync(Guid id)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.Eleves.AsNoTracking().SingleAsync(e => e.Id == id, Ct);
    }

    private static ModifierEleveApiRequest Modification(string prenom = "Awa", string nom = "Kader", string? adresse = "Quartier Boukoki, Niamey", DateTime? naissance = null) =>
        new(prenom, nom, naissance ?? new DateTime(2012, 4, 9), "Féminin", "Niamey", null, null, adresse);

    /// <summary>Sérialise comme JournalAuditDecisions.Ajouter (correctif du 2026-10-17) : les
    /// valeurs attendues d'une trace d'audit s'écrivent comme le dictionnaire que le service produit,
    /// jamais comme une chaîne JSON écrite à la main (fragile face à l'échappement Unicode par défaut).</summary>
    private static string Json(IReadOnlyDictionary<string, object?> valeurs) => System.Text.Json.JsonSerializer.Serialize(valeurs);

    // ----- Changement de statut : droit -----

    [Fact]
    public async Task Archiver_sans_le_droit_est_refuse_avec_un_message_clair_et_ne_change_rien()
    {
        var poste = await PreparerAsync(permissions: []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ChangerStatutAsync(poste.EleveId, poste.StatutTransfereId, Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver ou réactiver un élève. Demandez à un administrateur de le faire.", ex.Message);
        Assert.True((await LireAsync(poste.EleveId)).Actif);
        Assert.Empty(await AuditAsync(poste.EtablissementId));
    }

    [Fact]
    public async Task Archiver_avec_le_droit_change_le_statut_et_ecrit_l_historique_et_l_audit_lisible()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EleveChangerStatut]);

        await Service.ChangerStatutAsync(poste.EleveId, poste.StatutTransfereId, Ct);

        var eleve = await LireAsync(poste.EleveId);
        Assert.False(eleve.Actif);
        Assert.Equal(poste.StatutTransfereId, eleve.StatutEleveId);
        var entree = Assert.Single(await AuditAsync(poste.EtablissementId));
        Assert.Equal((ActionsAudit.Archivage, ModulesAudit.Eleve, nameof(Eleve), (Guid?)poste.EleveId, poste.UtilisateurId),
            (entree.Action, entree.Module, entree.TypeEntite, entree.EntiteId, entree.UtilisateurId));
        Assert.Equal(Json(new Dictionary<string, object?> { ["Statut"] = "Actif" }), entree.AnciennesValeurs);
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Eleve"] = "Awa Kader", ["Matricule"] = eleve.NumeroMatricule, ["Statut"] = "Transféré" }),
            entree.NouvellesValeurs);
        // Aucun identifiant technique dans la trace : elle se lit telle quelle dans le Journal d'audit.
        Assert.DoesNotContain(poste.EleveId.ToString(), entree.NouvellesValeurs);
        Assert.EndsWith("Statut : Actif → Transféré", LibellesAudit.Detail(entree.AnciennesValeurs, entree.NouvellesValeurs));
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Single(await contexte.HistoriquesStatutsEleves.Where(h => h.EleveId == poste.EleveId).ToListAsync(Ct));
    }

    [Fact]
    public async Task Reactiver_est_trace_comme_une_restauration_et_passer_d_un_inactif_a_un_autre_comme_une_modification()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EleveChangerStatut]);

        await Service.ChangerStatutAsync(poste.EleveId, poste.StatutTransfereId, Ct);
        await Service.ChangerStatutAsync(poste.EleveId, poste.StatutAbandonId, Ct);
        await Service.ChangerStatutAsync(poste.EleveId, poste.StatutActifId, Ct);

        var actions = (await AuditAsync(poste.EtablissementId)).Select(a => a.Action).ToArray();
        Assert.Equal([ActionsAudit.Archivage, ActionsAudit.Modification, ActionsAudit.Restauration], actions);
        Assert.True((await LireAsync(poste.EleveId)).Actif);
    }

    [Fact]
    public async Task Changer_le_statut_d_un_eleve_inconnu_dit_qu_il_est_introuvable()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EleveChangerStatut]);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ChangerStatutAsync(Guid.NewGuid(), poste.StatutTransfereId, Ct));

        Assert.Equal("Élève introuvable.", ex.Message);
    }

    // ----- Modification : droit, adresse, audit sans valeurs -----

    [Fact]
    public async Task Modifier_sans_le_droit_est_refuse()
    {
        var poste = await PreparerAsync(permissions: []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierEleveAsync(poste.EleveId, Modification(prenom: "Fatouma"), Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier un élève. Demandez à un administrateur de le faire.", ex.Message);
        Assert.Equal("Awa", (await LireAsync(poste.EleveId)).Prenom);
    }

    [Fact]
    public async Task Modifier_enregistre_l_adresse_la_remplace_puis_l_efface()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EleveModifier]);

        await Service.ModifierEleveAsync(poste.EleveId, Modification(adresse: "Quartier Koira Kano, Niamey"), Ct);
        Assert.Equal("Quartier Koira Kano, Niamey", (await LireAsync(poste.EleveId)).Adresse);

        await Service.ModifierEleveAsync(poste.EleveId, Modification(adresse: null), Ct);
        Assert.Null((await LireAsync(poste.EleveId)).Adresse);

        var eleves = await Service.ObtenirElevesAsync(Ct);
        Assert.Null(eleves.Single(e => e.Id == poste.EleveId).Adresse);
    }

    [Fact]
    public async Task L_audit_d_une_modification_nomme_les_champs_changes_sans_jamais_en_consigner_les_valeurs()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EleveModifier]);

        await Service.ModifierEleveAsync(poste.EleveId, Modification(nom: "Alio", adresse: "Quartier Koira Kano, Niamey", naissance: new DateTime(2012, 5, 1)), Ct);

        var entree = Assert.Single(await AuditAsync(poste.EtablissementId));
        Assert.Equal(ActionsAudit.Modification, entree.Action);
        var matricule = (await LireAsync(poste.EleveId)).NumeroMatricule;
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Eleve"] = "Awa Kader", ["Matricule"] = matricule, ["Champs"] = "Nom, Date de naissance, Adresse" }),
            entree.NouvellesValeurs);
        // Données personnelles d'un mineur : ni l'adresse, ni la date, ni le nouveau nom ne sont dans le journal.
        Assert.DoesNotContain("Koira", entree.NouvellesValeurs);
        Assert.DoesNotContain("2012", entree.NouvellesValeurs);
        Assert.DoesNotContain("Alio", entree.NouvellesValeurs);
        Assert.Null(entree.AnciennesValeurs);
    }

    [Fact]
    public async Task Une_modification_qui_ne_change_rien_n_ecrit_aucune_entree_d_audit()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EleveModifier]);

        await Service.ModifierEleveAsync(poste.EleveId, Modification(), Ct);

        Assert.Empty(await AuditAsync(poste.EtablissementId));
    }

    [Fact]
    public async Task Une_adresse_de_plus_de_250_caracteres_est_refusee_par_le_Domaine_et_rien_n_est_ecrit()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EleveModifier]);

        await Assert.ThrowsAsync<DomainException>(() => Service.ModifierEleveAsync(poste.EleveId, Modification(adresse: new string('A', 251)), Ct));

        Assert.Equal("Quartier Boukoki, Niamey", (await LireAsync(poste.EleveId)).Adresse);
        Assert.Empty(await AuditAsync(poste.EtablissementId));
    }

    [Fact]
    public async Task Creer_un_eleve_enregistre_son_adresse()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EleveCreer]);

        var id = await Service.CreerEleveAsync(
            new CreerEleveApiRequest($"N{Guid.NewGuid():N}"[..10], "Zara", "Moussa", new DateTime(2013, 2, 2), poste.StatutActifId, "Féminin", null, null, null, "Quartier Yantala, Niamey"), Ct);

        Assert.Equal("Quartier Yantala, Niamey", (await LireAsync(id)).Adresse);
    }

    [Fact]
    public async Task Sans_session_ouverte_les_services_restent_utilisables_pour_les_tests_et_l_amorcage_sans_audit()
    {
        var poste = await PreparerAsync(ouvrirSession: false);

        await Service.ChangerStatutAsync(poste.EleveId, poste.StatutTransfereId, Ct);

        Assert.False((await LireAsync(poste.EleveId)).Actif);
        Assert.Empty(await AuditAsync(poste.EtablissementId)); // l'audit exige un utilisateur
    }

    // ----- Tuteurs : droits et doublon -----

    [Fact]
    public async Task Ajouter_un_tuteur_ou_le_lier_exige_le_droit_correspondant()
    {
        var poste = await PreparerAsync(permissions: []);
        var tuteurs = new ServiceTuteursLocal();
        var liens = new ServiceElevesTuteursLocal();

        var refusCreation = await Assert.ThrowsAsync<DomainException>(() => tuteurs.CreerTuteurAsync(new CreerTuteurApiRequest("Fatima", "Souleymane", "+227 90 12 34 56", "Mère", null, true), Ct));
        var refusLien = await Assert.ThrowsAsync<DomainException>(() => liens.CreerEleveTuteurAsync(new CreerEleveTuteurApiRequest(poste.EleveId, Guid.NewGuid(), false, null), Ct));

        Assert.Equal("Vous n'avez pas le droit d'ajouter un tuteur. Demandez à un administrateur de le faire.", refusCreation.Message);
        Assert.Equal("Vous n'avez pas le droit de lier un tuteur à un élève. Demandez à un administrateur de le faire.", refusLien.Message);
    }

    [Fact]
    public async Task Un_tuteur_ne_se_lie_qu_une_fois_au_meme_eleve()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.TuteurCreer, CodesPermission.EleveTuteurCreer]);
        var tuteurs = new ServiceTuteursLocal();
        var liens = new ServiceElevesTuteursLocal();
        var tuteurId = await tuteurs.CreerTuteurAsync(new CreerTuteurApiRequest("Fatima", "Souleymane", "+227 90 12 34 56", "Mère", null, true), Ct);

        await liens.CreerEleveTuteurAsync(new CreerEleveTuteurApiRequest(poste.EleveId, tuteurId, true, 1), Ct);
        var ex = await Assert.ThrowsAsync<DomainException>(() => liens.CreerEleveTuteurAsync(new CreerEleveTuteurApiRequest(poste.EleveId, tuteurId, false, null), Ct));

        Assert.Equal("Ce tuteur est déjà lié à cet élève.", ex.Message);
        Assert.Single((await liens.ObtenirElevesTuteursAsync(Ct)).Where(l => l.EleveId == poste.EleveId));
    }

    [Fact]
    public async Task Justifier_une_absence_exige_le_droit_de_justification()
    {
        await PreparerAsync(permissions: []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => new ServicePresencesLocal().JustifierAsync(Guid.NewGuid(), new JustifierPresenceApiRequest(StatutJustificationApi.Justifiee), Ct));

        Assert.Equal("Vous n'avez pas le droit de justifier une absence. Demandez à un administrateur de le faire.", ex.Message);
    }

    // ----- Journal d'audit : lisibilité -----

    [Fact]
    public void Le_module_et_l_entite_eleve_ont_un_libelle_francais()
    {
        Assert.Equal("Élèves", LibellesAudit.Module(ModulesAudit.Eleve));
        Assert.Equal("Élève", LibellesAudit.Entite(nameof(Eleve)));
        Assert.Equal("Élève : Awa Kader · Matricule : NE-0042 · Champs modifiés : Nom, Adresse", LibellesAudit.Detail(null, "Eleve=Awa Kader;Matricule=NE-0042;Champs=Nom, Adresse"));
    }
}
