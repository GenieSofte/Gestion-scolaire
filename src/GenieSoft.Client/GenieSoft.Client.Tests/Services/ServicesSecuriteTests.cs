using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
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

/// <summary>Services locaux (SQLite) de Paramètres &gt; Compte et sécurité (RAPPORT.md §102) : postes (ce poste, statut fiable, droit), journal d'audit (droit, filtres, recherche, tri, pagination) et
/// profil du compte. Le changement de mot de passe et la gestion des comptes/rôles (création, désactivation, changement de rôle) sont couverts côté serveur depuis le correctif sécurité du 2026-10-17
/// (voir tests/GenieSoft.Application.Tests/Utilisateurs/) — ServiceUtilisateursLocal, qui gérait ces actions entièrement hors ligne en contournant le RBAC serveur, a été supprimé.
/// Chaque test crée son propre établissement : la base locale de test est PARTAGÉE, rien n'est supposé de son contenu.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServicesSecuriteTests : IDisposable
{
    public ServicesSecuriteTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private const string AncienMotDePasse = "AncienSecret-77";

    private sealed record Poste(Guid EtablissementId, Guid UtilisateurId, string NomUtilisateur);

    /// <summary>Crée un VRAI établissement et un VRAI utilisateur dans la base locale de test, pointe la configuration du poste dessus et ouvre la session (sauf demande contraire).</summary>
    private static async Task<Poste> PreparerAsync(bool ouvrirSession = true, string[]? permissions = null, bool actif = true, string nomComplet = "Moussa Traoré")
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var nom = $"u{Guid.NewGuid():N}"[..14];
        var utilisateur = new Utilisateur(etablissement.Id, nom, new LocalPasswordHasher().Hacher(AncienMotDePasse), nomComplet);
        if (!actif)
        {
            utilisateur.Desactiver(DateTime.UtcNow);
        }

        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        if (ouvrirSession)
        {
            SessionUtilisateur.Ouvrir(null, utilisateur.Id, nomComplet, permissions ?? []);
        }

        return new Poste(etablissement.Id, utilisateur.Id, nom);
    }

    private static async Task<Utilisateur> LireUtilisateurAsync(Guid id)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.Utilisateurs.AsNoTracking().SingleAsync(u => u.Id == id, Ct);
    }

    private static async Task<List<JournalAudit>> LireAuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).ToListAsync(Ct);
    }

    private static async Task<Guid> AjouterUtilisateurAsync(Guid etablissementId, string nomComplet)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var nom = $"u{Guid.NewGuid():N}"[..14];
        var utilisateur = new Utilisateur(etablissementId, nom, new LocalPasswordHasher().Hacher(AncienMotDePasse), nomComplet);
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync(Ct);
        return utilisateur.Id;
    }

    private static async Task<Guid> AjouterRoleAsync(Guid etablissementId, string nom)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var role = new Role($"R{Guid.NewGuid():N}"[..12], nom, systeme: false, etablissementId);
        contexte.Roles.Add(role);
        await contexte.SaveChangesAsync(Ct);
        return role.Id;
    }

    private static async Task AjouterUtilisateurRoleAsync(Guid etablissementId, Guid utilisateurId, Guid roleId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.UtilisateurRoles.Add(new UtilisateurRole(etablissementId, utilisateurId, roleId, rolePrincipal: true, attribuePar: null));
        await contexte.SaveChangesAsync(Ct);
    }

    private static async Task AjouterEntreeAsync(
        Guid etablissementId, Guid utilisateurId, string action, string? module, string? entite, DateTime quand, string? anciennes = null, string? nouvelles = null)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.JournauxAudit.Add(new JournalAudit(etablissementId, utilisateurId, action, quand, module, entite, Guid.NewGuid(), anciennes, nouvelles));
        await contexte.SaveChangesAsync(Ct);
    }

    private static readonly string[] Administrateur = [CodesPermission.JournalAuditConsulter, CodesPermission.AppareilConsulter];

    // ====================================================================================================
    // Postes
    // ====================================================================================================

    private static async Task<Guid> AjouterAppareilAsync(Guid etablissementId, string nom, Action<Appareil>? preparer = null)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var appareil = new Appareil(Guid.NewGuid(), etablissementId, nom, "Desktop");
        preparer?.Invoke(appareil);
        contexte.Appareils.Add(appareil);
        await contexte.SaveChangesAsync(Ct);
        return appareil.Id;
    }

    [Fact]
    public async Task Les_postes_disent_lequel_est_ce_poste_et_le_placent_en_premier()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        await AjouterAppareilAsync(poste.EtablissementId, "A-Poste secrétariat");
        var ceposte = await AjouterAppareilAsync(poste.EtablissementId, "Z-Poste direction");
        var service = new ServiceAppareilsLocal(() => ceposte);

        var postes = await service.ObtenirAppareilsAsync(Ct);

        Assert.Equal(2, postes.Count);
        Assert.Equal("Z-Poste direction", postes[0].NomAppareil);
        Assert.True(postes[0].EstCePoste);
        Assert.False(postes[1].EstCePoste);
    }

    [Fact]
    public async Task Sans_le_droit_de_consulter_les_postes_seul_ce_poste_est_visible()
    {
        var poste = await PreparerAsync(permissions: [CodesPermission.EtablissementModifier]);
        await AjouterAppareilAsync(poste.EtablissementId, "Poste secrétariat");
        var ceposte = await AjouterAppareilAsync(poste.EtablissementId, "Poste direction");
        var service = new ServiceAppareilsLocal(() => ceposte);

        var postes = await service.ObtenirAppareilsAsync(Ct);

        var visible = Assert.Single(postes);
        Assert.Equal(ceposte, visible.Id);
        Assert.True(visible.EstCePoste);
    }

    [Fact]
    public async Task Les_postes_d_un_autre_etablissement_ne_sont_jamais_listes()
    {
        var autre = await PreparerAsync(ouvrirSession: false);
        await AjouterAppareilAsync(autre.EtablissementId, "Poste d'une autre école");
        var poste = await PreparerAsync(permissions: Administrateur);
        var ceposte = await AjouterAppareilAsync(poste.EtablissementId, "Mon poste");
        var service = new ServiceAppareilsLocal(() => ceposte);

        var postes = await service.ObtenirAppareilsAsync(Ct);

        Assert.Equal(["Mon poste"], postes.Select(p => p.NomAppareil));
    }

    [Fact]
    public async Task Le_statut_de_licence_n_est_affiche_que_lorsque_la_copie_locale_est_fiable()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        var maintenant = DateTime.UtcNow;
        var autorise = await AjouterAppareilAsync(poste.EtablissementId, "1-Autorisé", a => a.Valider(maintenant));
        var refuse = await AjouterAppareilAsync(poste.EtablissementId, "2-Refusé", a => a.Refuser(maintenant));
        var enAttente = await AjouterAppareilAsync(poste.EtablissementId, "3-En attente");
        var incomplet = await AjouterAppareilAsync(poste.EtablissementId, "4-Incomplet",
            a => typeof(Appareil).GetProperty(nameof(Appareil.DateDebutAttente))!.SetValue(a, null));
        var service = new ServiceAppareilsLocal(() => autorise);

        var postes = (await service.ObtenirAppareilsAsync(Ct)).ToDictionary(p => p.Id);

        Assert.Equal(StatutLicenceAppareil.Autorise, postes[autorise].StatutLicence);
        Assert.Equal(StatutLicenceAppareil.Refuse, postes[refuse].StatutLicence);
        Assert.Equal(StatutLicenceAppareil.EnAttente, postes[enAttente].StatutLicence);
        Assert.NotNull(postes[enAttente].DateDebutAttente);
        // Une ligne « en attente » sans date de début est la valeur PAR DÉFAUT d'une copie incomplète : on n'affiche rien plutôt qu'un statut faux.
        Assert.Null(postes[incomplet].StatutLicence);
    }

    [Fact]
    public async Task Une_copie_du_poste_est_signalee_et_la_derniere_synchronisation_remontee()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        var sync = new DateTime(2026, 10, 10, 9, 30, 0, DateTimeKind.Utc);
        var copie = await AjouterAppareilAsync(poste.EtablissementId, "Poste copié", a =>
        {
            a.EnregistrerContact("empreinte-principale", DateTime.UtcNow);
            a.EnregistrerContact("empreinte-de-la-copie", DateTime.UtcNow);
            a.MarquerSynchronise(sync, DateTime.UtcNow);
        });
        var service = new ServiceAppareilsLocal(() => Guid.NewGuid());

        var lu = Assert.Single(await service.ObtenirAppareilsAsync(Ct));

        Assert.Equal(copie, lu.Id);
        Assert.True(lu.CopieDetectee);
        Assert.Equal(sync, lu.DerniereSync);
    }

    // ====================================================================================================
    // Journal d'audit
    // ====================================================================================================

    private static readonly ServiceJournalAuditLocal Journal = new();

    private static readonly DateTime Midi = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Sans_le_droit_de_consulter_le_journal_aucune_lecture_n_est_possible()
    {
        await PreparerAsync(permissions: [CodesPermission.EtablissementModifier]);

        var tout = await Assert.ThrowsAsync<DomainException>(() => Journal.ObtenirJournalAuditAsync(Ct));
        var page = await Assert.ThrowsAsync<DomainException>(() => Journal.ObtenirPageAsync(new FiltreJournal(), 1, 50, Ct));
        var options = await Assert.ThrowsAsync<DomainException>(() => Journal.ObtenirOptionsFiltreAsync(Ct));

        Assert.All([tout, page, options], e => Assert.Equal("Le journal d'audit est réservé aux administrateurs.", e.Message));
    }

    [Fact]
    public async Task La_page_est_filtree_par_la_base_triee_du_plus_recent_au_plus_ancien_et_decoupee()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        for (var i = 0; i < 7; i++)
        {
            await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi.AddMinutes(i), nouvelles: $"Nom=Type {i}");
        }

        var page1 = await Journal.ObtenirPageAsync(new FiltreJournal(), 1, 3, Ct);
        var page3 = await Journal.ObtenirPageAsync(new FiltreJournal(), 3, 3, Ct);
        var horsBornes = await Journal.ObtenirPageAsync(new FiltreJournal(), 99, 3, Ct);

        Assert.Equal(7, page1.Total);
        Assert.Equal(3, page1.TotalPages);
        Assert.Equal(["Nom=Type 6", "Nom=Type 5", "Nom=Type 4"], page1.Entrees.Select(e => e.NouvellesValeurs));
        Assert.Equal(["Nom=Type 0"], page3.Entrees.Select(e => e.NouvellesValeurs));
        Assert.Equal(3, horsBornes.Page);
        Assert.Equal(page3.Entrees.Select(e => e.Id), horsBornes.Entrees.Select(e => e.Id));
    }

    [Fact]
    public async Task Le_tri_ancien_d_abord_inverse_l_ordre()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=Premier");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi.AddHours(1), nouvelles: "Nom=Second");

        var page = await Journal.ObtenirPageAsync(new FiltreJournal(PlusRecentDabord: false), 1, 10, Ct);

        Assert.Equal(["Nom=Premier", "Nom=Second"], page.Entrees.Select(e => e.NouvellesValeurs));
    }

    [Fact]
    public async Task Le_tri_par_utilisateur_classe_par_nom_d_auteur_puis_du_plus_recent_au_plus_ancien()
    {
        var poste = await PreparerAsync(permissions: Administrateur, nomComplet: "Moussa Traoré");
        var aminata = await AjouterUtilisateurAsync(poste.EtablissementId, "Aminata Souleymane");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=M1");
        await AjouterEntreeAsync(poste.EtablissementId, aminata, "creation", "frais", "TypeFrais", Midi.AddMinutes(1), nouvelles: "Nom=A1");
        await AjouterEntreeAsync(poste.EtablissementId, aminata, "creation", "frais", "TypeFrais", Midi.AddMinutes(2), nouvelles: "Nom=A2");

        var page = await Journal.ObtenirPageAsync(new FiltreJournal(TriParUtilisateur: true), 1, 10, Ct);

        Assert.Equal(["Nom=A2", "Nom=A1", "Nom=M1"], page.Entrees.Select(e => e.NouvellesValeurs));
        Assert.Equal(["Aminata Souleymane", "Aminata Souleymane", "Moussa Traoré"], page.Entrees.Select(e => e.NomUtilisateur));
    }

    [Fact]
    public async Task Les_filtres_module_action_auteur_et_periode_s_appliquent_ensemble()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        var aminata = await AjouterUtilisateurAsync(poste.EtablissementId, "Aminata Souleymane");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=cible-frais-moussa");
        await AjouterEntreeAsync(poste.EtablissementId, aminata, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=autre-auteur");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "modification", "frais", "TypeFrais", Midi, nouvelles: "Nom=autre-action");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "academique", "AnneeScolaire", Midi, nouvelles: "Nom=autre-module");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi.AddDays(-10), nouvelles: "Nom=trop-ancien");

        var page = await Journal.ObtenirPageAsync(
            new FiltreJournal(UtilisateurId: poste.UtilisateurId, Module: "frais", Action: "creation", DebutUtc: Midi.AddDays(-1), FinUtc: Midi.AddDays(1)), 1, 10, Ct);

        Assert.Equal(["Nom=cible-frais-moussa"], page.Entrees.Select(e => e.NouvellesValeurs));
        Assert.Equal(1, page.Total);
    }

    [Fact]
    public async Task La_fin_de_periode_est_exclue_et_le_debut_inclus()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=pile-au-debut");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi.AddHours(2), nouvelles: "Nom=pile-a-la-fin");

        var page = await Journal.ObtenirPageAsync(new FiltreJournal(DebutUtc: Midi, FinUtc: Midi.AddHours(2)), 1, 10, Ct);

        Assert.Equal(["Nom=pile-au-debut"], page.Entrees.Select(e => e.NouvellesValeurs));
    }

    [Fact]
    public async Task La_recherche_traduit_le_libelle_lu_en_code_stocke()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "changement_mot_de_passe", "utilisateur", "Utilisateur", Midi, nouvelles: "Utilisateur=x");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=Cantine");

        var parAction = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "mot de passe"), 1, 10, Ct);
        var parModule = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "Frais de scolarité"), 1, 10, Ct);
        var parEntite = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "type de frais"), 1, 10, Ct);

        Assert.Equal(["changement_mot_de_passe"], parAction.Entrees.Select(e => e.Action));
        Assert.Equal(["creation"], parModule.Entrees.Select(e => e.Action));
        Assert.Equal(["TypeFrais"], parEntite.Entrees.Select(e => e.TypeEntite));
    }

    [Fact]
    public async Task La_recherche_trouve_un_auteur_sans_tenir_compte_des_accents_ni_de_la_casse()
    {
        var poste = await PreparerAsync(permissions: Administrateur, nomComplet: "Moussa Traoré");
        var sekou = await AjouterUtilisateurAsync(poste.EtablissementId, "Sékou Diallo");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=A");
        await AjouterEntreeAsync(poste.EtablissementId, sekou, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=B");

        var page = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "SEKOU"), 1, 10, Ct);

        Assert.Equal(["Sékou Diallo"], page.Entrees.Select(e => e.NomUtilisateur));
    }

    [Fact]
    public async Task La_recherche_trouve_une_valeur_enregistree_et_traite_les_jokers_comme_du_texte()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "modification", "frais", "GrilleTarifaire", Midi,
            anciennes: "Type=Uniforme;Montant=45000", nouvelles: "Type=Uniforme;Montant=50000");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=Remise 50%");

        var parValeur = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "uniforme"), 1, 10, Ct);
        var pourcent = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "%"), 1, 10, Ct);
        var souligne = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "_"), 1, 10, Ct);

        Assert.Equal(["GrilleTarifaire"], parValeur.Entrees.Select(e => e.TypeEntite));
        Assert.Equal(["TypeFrais"], pourcent.Entrees.Select(e => e.TypeEntite));
        Assert.Empty(souligne.Entrees);
    }

    [Fact]
    public async Task La_recherche_retrouve_un_mot_accentue_stocke_echappe_dans_le_json_du_serveur()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        // Les gestionnaires du serveur écrivent du JSON : « é » y est stocké « é », « ' » « ' » (RAPPORT.md §104).
        var json = JsonSerializer.Serialize(new { MotifAnnulation = "Réunion de l'économat" });
        Assert.Contains("R\\u00E9union", json);
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "annulation", "recu", "Recu", Midi, nouvelles: json);
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "annulation", "recu", "Recu", Midi, nouvelles: JsonSerializer.Serialize(new { MotifAnnulation = "Erreur de saisie" }));

        var accent = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "Réunion"), 1, 10, Ct);
        var apostrophe = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "l'économat"), 1, 10, Ct);
        var sansAccent = await Journal.ObtenirPageAsync(new FiltreJournal(Texte: "saisie"), 1, 10, Ct);

        Assert.Equal(1, accent.Total);
        Assert.Equal(1, apostrophe.Total);
        Assert.Equal(1, sansAccent.Total);
    }

    [Fact]
    public async Task Les_anciennes_et_nouvelles_valeurs_et_l_auteur_sont_remontees()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "modification", "frais", "GrilleTarifaire", Midi, anciennes: "Montant=45000", nouvelles: "Montant=50000");

        var entree = Assert.Single((await Journal.ObtenirPageAsync(new FiltreJournal(), 1, 10, Ct)).Entrees);

        Assert.Equal("Montant=45000", entree.AnciennesValeurs);
        Assert.Equal("Montant=50000", entree.NouvellesValeurs);
        Assert.Equal(poste.UtilisateurId, entree.UtilisateurId);
        Assert.Equal("Moussa Traoré", entree.NomUtilisateur);
    }

    [Fact]
    public async Task Un_auteur_absent_de_la_base_locale_se_lit_utilisateur_inconnu()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        await AjouterEntreeAsync(poste.EtablissementId, Guid.NewGuid(), "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=A");

        var entree = Assert.Single((await Journal.ObtenirPageAsync(new FiltreJournal(), 1, 10, Ct)).Entrees);

        Assert.Equal("Utilisateur inconnu", entree.NomUtilisateur);
    }

    [Fact]
    public async Task Le_journal_d_un_autre_etablissement_n_est_jamais_lu()
    {
        var autre = await PreparerAsync(ouvrirSession: false);
        await AjouterEntreeAsync(autre.EtablissementId, autre.UtilisateurId, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=autre-ecole");
        var poste = await PreparerAsync(permissions: Administrateur);
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi, nouvelles: "Nom=mon-ecole");

        var page = await Journal.ObtenirPageAsync(new FiltreJournal(), 1, 10, Ct);

        Assert.Equal(["Nom=mon-ecole"], page.Entrees.Select(e => e.NouvellesValeurs));
        Assert.Equal(1, page.Total);
    }

    [Fact]
    public async Task Les_options_de_filtre_ne_listent_que_ce_que_le_journal_contient()
    {
        var poste = await PreparerAsync(permissions: Administrateur, nomComplet: "Moussa Traoré");
        var aminata = await AjouterUtilisateurAsync(poste.EtablissementId, "Aminata Souleymane");
        await AjouterUtilisateurAsync(poste.EtablissementId, "Sans aucune entrée");
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi);
        await AjouterEntreeAsync(poste.EtablissementId, aminata, "creation", "utilisateur", "Utilisateur", Midi);
        await AjouterEntreeAsync(poste.EtablissementId, aminata, "archivage", "frais", "TypeFrais", Midi);

        var options = await Journal.ObtenirOptionsFiltreAsync(Ct);

        Assert.Equal(["Aminata Souleymane", "Moussa Traoré"], options.Auteurs.Select(a => a.Nom));
        Assert.Equal(["frais", "utilisateur"], options.Modules);
        Assert.Equal(["archivage", "creation"], options.Actions);
    }

    [Fact]
    public async Task La_taille_de_page_est_bornee()
    {
        var poste = await PreparerAsync(permissions: Administrateur);
        await AjouterEntreeAsync(poste.EtablissementId, poste.UtilisateurId, "creation", "frais", "TypeFrais", Midi);

        var enorme = await Journal.ObtenirPageAsync(new FiltreJournal(), 1, 100000, Ct);
        var nulle = await Journal.ObtenirPageAsync(new FiltreJournal(), 1, 0, Ct);

        Assert.Equal(200, enorme.TaillePage);
        Assert.Equal(1, nulle.TaillePage);
    }

    // ====================================================================================================
    // Mon compte
    // ====================================================================================================

    [Fact]
    public async Task Le_profil_porte_le_nom_l_identifiant_le_role_et_l_etablissement()
    {
        var poste = await PreparerAsync();
        var roleId = await AjouterRoleAsync(poste.EtablissementId, "Comptable test");
        await AjouterUtilisateurRoleAsync(poste.EtablissementId, poste.UtilisateurId, roleId);

        var profil = await new ServiceMonCompteLocal().ObtenirAsync(Ct);

        Assert.NotNull(profil);
        Assert.Equal(poste.UtilisateurId, profil.Id);
        Assert.Equal("Moussa Traoré", profil.NomComplet);
        Assert.Equal(poste.NomUtilisateur, profil.NomUtilisateur);
        Assert.Equal("Comptable test", profil.RoleNom);
        Assert.Equal("École de Test", profil.EtablissementNom);
    }

    [Fact]
    public async Task Sans_session_il_n_y_a_pas_de_profil()
    {
        await PreparerAsync(ouvrirSession: false);

        Assert.Null(await new ServiceMonCompteLocal().ObtenirAsync(Ct));
    }

    [Fact]
    public async Task Un_compte_absent_de_la_base_locale_donne_un_profil_vide_et_non_une_erreur()
    {
        await PreparerAsync(ouvrirSession: false);
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Inconnu", []);

        Assert.Null(await new ServiceMonCompteLocal().ObtenirAsync(Ct));
    }

    [Fact]
    public void Le_profil_ne_contient_aucun_champ_secret()
    {
        var champs = typeof(ProfilCompte).GetProperties().Select(p => p.Name).ToList();

        Assert.DoesNotContain(champs, c => c.Contains("MotDePasse", StringComparison.OrdinalIgnoreCase) || c.Contains("Hash", StringComparison.OrdinalIgnoreCase));
    }
}
