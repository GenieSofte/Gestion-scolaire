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

/// <summary>Service local des enseignants (RAPPORT.md §108) : droits contrôlés SUR LE POSTE (avant, tout utilisateur connecté pouvait modifier ou archiver un enseignant ; seul le serveur refusait, à la
/// synchronisation), trace lisible dans le Journal d'audit (noms, jamais d'identifiants ; pour une modification, seulement les NOMS des champs changés, jamais leurs valeurs) et matières préservées.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceEnseignantsLocalDroitsEtAuditTests : IDisposable
{
    public ServiceEnseignantsLocalDroitsEtAuditTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceEnseignantsLocal Service = new();

    private sealed record Poste(Guid EtablissementId, Guid UtilisateurId, Guid EnseignantId, Guid StatutId, Guid Maths, Guid Physique, Guid Histoire);

    private static async Task<Poste> PreparerAsync(string[]? permissions = null)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var statut = new StatutEnseignant($"P{Guid.NewGuid():N}"[..10], "Permanent", false, etablissement.Id);
        contexte.StatutsEnseignants.Add(statut);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher("Secret-1234567"), "Mariama Issa");
        contexte.Utilisateurs.Add(utilisateur);
        var enseignant = new Enseignant(etablissement.Id, "Zeinabou", "Moussa", statut.Id, "ENS-0042", "Féminin", "+227 90 11 22 33", "Licence", "Mathématiques", "zeinabou@ecole.ne");
        contexte.Enseignants.Add(enseignant);
        var maths = new Matiere(etablissement.Id, "Mathématiques");
        var physique = new Matiere(etablissement.Id, "Physique");
        var histoire = new Matiere(etablissement.Id, "Histoire");
        contexte.Matieres.AddRange(maths, physique, histoire);
        contexte.EnseignantsMatieres.Add(new EnseignantMatiere(etablissement.Id, enseignant.Id, maths.Id));
        contexte.EnseignantsMatieres.Add(new EnseignantMatiere(etablissement.Id, enseignant.Id, physique.Id));
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Mariama Issa", permissions ?? []);
        return new Poste(etablissement.Id, utilisateur.Id, enseignant.Id, statut.Id, maths.Id, physique.Id, histoire.Id);
    }

    private static async Task<List<JournalAudit>> AuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).OrderBy(a => a.Horodatage).ToListAsync(Ct);
    }

    private static async Task<Enseignant> LireAsync(Guid id)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.Enseignants.AsNoTracking().SingleAsync(e => e.Id == id, Ct);
    }

    private static async Task<HashSet<Guid>> MatieresAsync(Guid enseignantId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return (await contexte.EnseignantsMatieres.AsNoTracking().Where(m => m.EnseignantId == enseignantId && !m.EstSupprime).Select(m => m.MatiereId).ToListAsync(Ct)).ToHashSet();
    }

    private static ModifierEnseignantApiRequest Modification(Poste poste, string prenom = "Zeinabou", string nom = "Moussa", string? telephone = "+227 90 11 22 33", string? email = "zeinabou@ecole.ne",
        IReadOnlyList<Guid>? matieres = null) =>
        new(prenom, nom, poste.StatutId, "Féminin", telephone, "Licence", "Mathématiques", email, matieres);

    /// <summary>Sérialise comme JournalAuditDecisions.Ajouter (correctif du 2026-10-17) : les
    /// valeurs attendues d'une trace d'audit s'écrivent comme le dictionnaire que le service produit,
    /// jamais comme une chaîne JSON écrite à la main (fragile face à l'échappement Unicode par défaut).</summary>
    private static string Json(IReadOnlyDictionary<string, object?> valeurs) => System.Text.Json.JsonSerializer.Serialize(valeurs);

    // ----- Archiver / Réactiver : droit -----

    [Fact]
    public async Task Archiver_sans_le_droit_est_refuse_avec_un_message_clair_et_ne_change_rien()
    {
        var poste = await PreparerAsync(permissions: []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ChangerStatutActifEnseignantAsync(poste.EnseignantId, false, Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver un enseignant. Demandez à un administrateur de le faire.", ex.Message);
        Assert.True((await LireAsync(poste.EnseignantId)).Actif);
        Assert.Empty(await AuditAsync(poste.EtablissementId));
    }

    [Fact]
    public async Task Reactiver_sans_le_droit_est_refuse_avec_son_propre_message()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantDesactiver]);
        await Service.ChangerStatutActifEnseignantAsync(poste.EnseignantId, false, Ct);
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir(null, poste.UtilisateurId, "Mariama Issa", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ChangerStatutActifEnseignantAsync(poste.EnseignantId, true, Ct));

        Assert.Equal("Vous n'avez pas le droit de réactiver un enseignant. Demandez à un administrateur de le faire.", ex.Message);
        Assert.False((await LireAsync(poste.EnseignantId)).Actif);
    }

    // ----- Archiver / Réactiver : audit -----

    [Fact]
    public async Task Archiver_avec_le_droit_change_l_etat_et_ecrit_une_trace_lisible_sans_identifiant()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantDesactiver]);

        await Service.ChangerStatutActifEnseignantAsync(poste.EnseignantId, false, Ct);

        Assert.False((await LireAsync(poste.EnseignantId)).Actif);
        var entree = Assert.Single(await AuditAsync(poste.EtablissementId));
        Assert.Equal((ActionsAudit.Archivage, ModulesAudit.Enseignant, nameof(Enseignant), (Guid?)poste.EnseignantId, poste.UtilisateurId),
            (entree.Action, entree.Module, entree.TypeEntite, entree.EntiteId, entree.UtilisateurId));
        Assert.Equal(Json(new Dictionary<string, object?> { ["Statut"] = "Actif" }), entree.AnciennesValeurs);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Enseignant"] = "Zeinabou Moussa", ["Statut"] = "Archivé" }), entree.NouvellesValeurs);
        Assert.DoesNotContain(poste.EnseignantId.ToString(), entree.NouvellesValeurs);
        Assert.EndsWith("Statut : Actif → Archivé", LibellesAudit.Detail(entree.AnciennesValeurs, entree.NouvellesValeurs));
        Assert.Equal("Enseignants", LibellesAudit.Module(ModulesAudit.Enseignant));
        Assert.Equal("Enseignant", LibellesAudit.Entite(nameof(Enseignant)));
    }

    [Fact]
    public async Task Reactiver_est_trace_comme_une_restauration()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantDesactiver]);

        await Service.ChangerStatutActifEnseignantAsync(poste.EnseignantId, false, Ct);
        await Service.ChangerStatutActifEnseignantAsync(poste.EnseignantId, true, Ct);

        Assert.Equal([ActionsAudit.Archivage, ActionsAudit.Restauration], (await AuditAsync(poste.EtablissementId)).Select(a => a.Action));
        Assert.True((await LireAsync(poste.EnseignantId)).Actif);
    }

    [Fact]
    public async Task Redemander_l_etat_deja_en_place_ne_change_rien_et_ne_pollue_pas_le_journal()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantDesactiver]);

        await Service.ChangerStatutActifEnseignantAsync(poste.EnseignantId, true, Ct);
        await Service.ChangerStatutActifEnseignantAsync(poste.EnseignantId, false, Ct);
        await Service.ChangerStatutActifEnseignantAsync(poste.EnseignantId, false, Ct);

        Assert.Single(await AuditAsync(poste.EtablissementId));
    }

    [Fact]
    public async Task Changer_le_statut_d_un_enseignant_inconnu_dit_qu_il_est_introuvable()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantDesactiver]);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ChangerStatutActifEnseignantAsync(Guid.NewGuid(), false, Ct));

        Assert.Equal("Enseignant introuvable.", ex.Message);
        Assert.Empty(await AuditAsync(poste.EtablissementId));
    }

    // ----- Modifier -----

    [Fact]
    public async Task Modifier_sans_le_droit_est_refuse_et_ne_change_rien()
    {
        var poste = await PreparerAsync(permissions: []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierEnseignantAsync(poste.EnseignantId, Modification(poste, prenom: "Fatouma"), Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier un enseignant. Demandez à un administrateur de le faire.", ex.Message);
        Assert.Equal("Zeinabou", (await LireAsync(poste.EnseignantId)).Prenom);
        Assert.Empty(await AuditAsync(poste.EtablissementId));
    }

    [Fact]
    public async Task Modifier_ne_consigne_que_les_noms_des_champs_changes_jamais_leurs_valeurs()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantModifier]);

        await Service.ModifierEnseignantAsync(poste.EnseignantId, Modification(poste, prenom: "Fatouma", telephone: "+227 96 55 44 33", email: null), Ct);

        var enseignant = await LireAsync(poste.EnseignantId);
        Assert.Equal(("Fatouma", "+227 96 55 44 33", null), (enseignant.Prenom, enseignant.Telephone, enseignant.Email));
        var entree = Assert.Single(await AuditAsync(poste.EtablissementId));
        Assert.Equal((ActionsAudit.Modification, ModulesAudit.Enseignant), (entree.Action, entree.Module));
        // L'enseignant est désigné par son nom d'AVANT la modification ; seuls les noms des champs changés sont consignés.
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Enseignant"] = "Zeinabou Moussa", ["Champs"] = "Prénom, Téléphone, Email" }),
            entree.NouvellesValeurs);
        Assert.DoesNotContain("96 55 44 33", entree.NouvellesValeurs);
        Assert.DoesNotContain("Fatouma", entree.NouvellesValeurs);
    }

    [Fact]
    public async Task Une_modification_qui_ne_change_rien_n_ecrit_aucune_trace()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantModifier]);

        await Service.ModifierEnseignantAsync(poste.EnseignantId, Modification(poste), Ct);

        Assert.Empty(await AuditAsync(poste.EtablissementId));
    }

    [Fact]
    public async Task Les_matieres_enseignees_sont_remplacees_et_tracees_et_null_les_laisse_inchangees()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantModifier]);

        // null = ne pas toucher aux matières (liste pas lue côté écran) : rien ne change, rien n'est tracé.
        await Service.ModifierEnseignantAsync(poste.EnseignantId, Modification(poste, matieres: null), Ct);
        Assert.True((await MatieresAsync(poste.EnseignantId)).SetEquals([poste.Maths, poste.Physique]));
        Assert.Empty(await AuditAsync(poste.EtablissementId));

        // Même ensemble dans un autre ordre : pas de modification.
        await Service.ModifierEnseignantAsync(poste.EnseignantId, Modification(poste, matieres: [poste.Physique, poste.Maths]), Ct);
        Assert.Empty(await AuditAsync(poste.EtablissementId));

        // Un autre ensemble : remplacé et tracé.
        await Service.ModifierEnseignantAsync(poste.EnseignantId, Modification(poste, matieres: [poste.Maths, poste.Histoire]), Ct);
        Assert.True((await MatieresAsync(poste.EnseignantId)).SetEquals([poste.Maths, poste.Histoire]));
        var entree = Assert.Single(await AuditAsync(poste.EtablissementId));
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Enseignant"] = "Zeinabou Moussa", ["Champs"] = "Matières enseignées" }),
            entree.NouvellesValeurs);

        // Une liste vide retire toutes les matières (volontaire, contrairement à null).
        await Service.ModifierEnseignantAsync(poste.EnseignantId, Modification(poste, matieres: []), Ct);
        Assert.Empty(await MatieresAsync(poste.EnseignantId));
    }

    [Fact]
    public async Task Modifier_un_enseignant_inconnu_dit_qu_il_est_introuvable()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantModifier]);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierEnseignantAsync(Guid.NewGuid(), Modification(poste), Ct));

        Assert.Equal("Enseignant introuvable.", ex.Message);
    }

    // ----- Numéro de carte d'identité et années d'expérience -----

    [Fact]
    public async Task La_creation_enregistre_le_numero_de_carte_d_identite_et_les_annees_d_experience()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantCreer]);

        var id = await Service.CreerEnseignantAsync(new CreerEnseignantApiRequest("Amadou", "Ibrahim", poste.StatutId, null, null, null, null, null, null, null,
            NumeroCarteIdentite: "NE-1234567", AnneesExperience: 4), Ct);

        var enseignant = await LireAsync(id);
        Assert.Equal("NE-1234567", enseignant.NumeroCarteIdentite);
        Assert.Equal(4, enseignant.AnneesExperience);
    }

    [Fact]
    public async Task La_modification_du_numero_de_carte_d_identite_n_ecrit_que_le_nom_du_champ_dans_le_journal()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EnseignantModifier]);

        await Service.ModifierEnseignantAsync(poste.EnseignantId, Modification(poste) with { NumeroCarteIdentite = "NE-1234567", AnneesExperience = 7 }, Ct);

        var enseignant = await LireAsync(poste.EnseignantId);
        Assert.Equal("NE-1234567", enseignant.NumeroCarteIdentite);
        Assert.Equal(7, enseignant.AnneesExperience);
        var entree = Assert.Single(await AuditAsync(poste.EtablissementId));
        Assert.Equal(Json(new Dictionary<string, object?> { ["Enseignant"] = "Zeinabou Moussa", ["Champs"] = "Numéro de carte d'identité, Années d'expérience" }),
            entree.NouvellesValeurs);
        Assert.DoesNotContain("NE-1234567", entree.NouvellesValeurs);
    }
}
