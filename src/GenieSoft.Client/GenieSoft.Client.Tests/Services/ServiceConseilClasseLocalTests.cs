using System;
using System.Collections.Generic;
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

/// <summary>Le conseil de classe et les appréciations de matière sur une VRAIE base SQLite locale (RAPPORT.md §121) : ce qui est enregistré se relit, chaque
/// changement est tracé au Journal d'audit (champs modifiés seulement), un enregistrement identique ne touche à rien, un échec n'enregistre rien, et les droits sont
/// ceux de la matrice (le conseil : générer les bulletins ; une appréciation : saisir des notes). Chaque test crée son propre établissement : la base locale de
/// test est PARTAGÉE, rien n'est supposé de son contenu.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceConseilClasseLocalTests : IDisposable
{
    public ServiceConseilClasseLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceConseilClasseLocal Conseil = new();

    private static readonly string[] Direction = [CodesPermission.BulletinGenerer, CodesPermission.NoteCreer];
    private static readonly string[] Enseignant = [CodesPermission.NoteCreer];

    /// <summary>Aminata et Boubacar sont inscrits dans la classe ; Zeinabou est inscrite ailleurs (pas dans cette classe).</summary>
    private sealed record Monde(Guid EtablissementId, Guid UtilisateurId, Guid ClasseId, Guid PeriodeId, Guid MatiereId, Guid Aminata, Guid Boubacar, Guid Zeinabou);

    private static async Task<Monde> CreerMondeAsync(string[] permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher("Secret-1234567"), "Mariama Issa");
        contexte.Utilisateurs.Add(utilisateur);

        var annee = new AnneeScolaire(etablissement.Id, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
        contexte.AnneesScolaires.Add(annee);
        var periode = new PeriodeNotation(etablissement.Id, annee.Id, "Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 15));
        contexte.PeriodesNotation.Add(periode);
        var niveau = new NiveauClasse(etablissement.Id, "6ème", Cycle.College);
        contexte.NiveauxClasses.Add(niveau);
        var classe = new Classe(etablissement.Id, "6ème A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
        var autreClasse = new Classe(etablissement.Id, "6ème B", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
        contexte.Classes.AddRange(classe, autreClasse);
        var matiere = new Matiere(etablissement.Id, "Mathématiques");
        contexte.Matieres.Add(matiere);

        var actif = new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, etablissement.Id, true);
        contexte.StatutsEleves.Add(actif);
        var eleves = new[] { "Aminata", "Boubacar", "Zeinabou" }
            .Select((prenom, i) => new Eleve(etablissement.Id, $"M{Guid.NewGuid():N}"[..10], prenom, "Souleymane", new DateTime(2012, 1, 1 + i), actif.Id, "Féminin", "Niamey", null, null, null))
            .ToList();
        contexte.Eleves.AddRange(eleves);
        contexte.Inscriptions.AddRange(
            new Inscription(etablissement.Id, eleves[0].Id, annee.Id, classe.Id, TypeInscription.Nouvelle),
            new Inscription(etablissement.Id, eleves[1].Id, annee.Id, classe.Id, TypeInscription.Nouvelle),
            new Inscription(etablissement.Id, eleves[2].Id, annee.Id, autreClasse.Id, TypeInscription.Nouvelle));
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Mariama Issa", permissions);
        return new Monde(etablissement.Id, utilisateur.Id, classe.Id, periode.Id, matiere.Id, eleves[0].Id, eleves[1].Id, eleves[2].Id);
    }

    private static async Task<List<JournalAudit>> LireAuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).OrderBy(a => a.Horodatage).ToListAsync(Ct);
    }

    private static async Task<List<DecisionConseilClasse>> LireLignesConseilAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.DecisionsConseilClasse.AsNoTracking().Where(d => d.EtablissementId == etablissementId).ToListAsync(Ct);
    }

    private static async Task<List<AppreciationMatiere>> LireLignesAppreciationsAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.AppreciationsMatiere.AsNoTracking().Where(a => a.EtablissementId == etablissementId).ToListAsync(Ct);
    }

    private static DecisionConseilSaisie Saisie(Guid eleve, string? conduite = "Bien", string? distinction = "Félicitations", string? decision = "Passe",
        string? appreciation = "Excellent trimestre.", string? motif = null) =>
        new(eleve, conduite, null, distinction, decision, appreciation, motif);

    // =====================================================================================================
    // Le conseil de classe
    // =====================================================================================================

    [Fact]
    public async Task Enregistrer_le_conseil_cree_une_ligne_par_eleve_et_se_relit()
    {
        var monde = await CreerMondeAsync(Direction);

        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata), Saisie(monde.Boubacar, "Passable", null, "Redouble", null, "Absences nombreuses.")], Ct);

        var relues = await Conseil.ObtenirDecisionsAsync(monde.ClasseId, monde.PeriodeId, Ct);
        Assert.Equal(2, relues.Count);
        var aminata = relues.Single(d => d.EleveId == monde.Aminata);
        Assert.Equal(("Bien", null, "Félicitations", "Passe", "Excellent trimestre.", null),
            (aminata.Conduite, aminata.Travail, aminata.Distinction, aminata.Decision, aminata.AppreciationGenerale, aminata.MotifEcart));
        var boubacar = relues.Single(d => d.EleveId == monde.Boubacar);
        Assert.Equal(("Passable", null, "Redouble", "Absences nombreuses."), (boubacar.Conduite, boubacar.Distinction, boubacar.Decision, boubacar.MotifEcart));
        Assert.All(await LireLignesConseilAsync(monde.EtablissementId), d => Assert.Equal(monde.UtilisateurId, d.AuteurId));
    }

    [Fact]
    public async Task Chaque_creation_est_tracee_au_journal_d_audit()
    {
        var monde = await CreerMondeAsync(Direction);

        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata)], Ct);

        var audit = Assert.Single(await LireAuditAsync(monde.EtablissementId));
        Assert.Equal(ActionsAudit.Creation, audit.Action);
        Assert.Equal(nameof(DecisionConseilClasse), audit.TypeEntite);
        Assert.Equal(ModulesAudit.Notes, audit.Module);
        Assert.Contains("\"Decision\":\"Passe\"", audit.NouvellesValeurs);
        Assert.Contains("\"Conduite\":\"Bien\"", audit.NouvellesValeurs);
        Assert.Null(audit.AnciennesValeurs);
    }

    [Fact]
    public async Task Enregistrer_deux_fois_la_meme_chose_ne_change_rien_et_ne_trace_rien()
    {
        var monde = await CreerMondeAsync(Direction);
        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata)], Ct);
        var avant = (await LireLignesConseilAsync(monde.EtablissementId)).Single();

        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata)], Ct);

        var lignes = await LireLignesConseilAsync(monde.EtablissementId);
        var apres = Assert.Single(lignes);
        Assert.Equal(avant.Id, apres.Id);
        Assert.Single(await LireAuditAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Modifier_un_choix_ne_trace_que_le_champ_qui_change()
    {
        var monde = await CreerMondeAsync(Direction);
        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata)], Ct);

        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata, decision: "Redouble", motif: "Décision du chef d'établissement.")], Ct);

        Assert.Single(await LireLignesConseilAsync(monde.EtablissementId));
        var audit = (await LireAuditAsync(monde.EtablissementId))[1];
        Assert.Equal(ActionsAudit.Modification, audit.Action);
        Assert.Contains("\"Decision\":\"Redouble\"", audit.NouvellesValeurs);
        Assert.Contains("\"MotifEcart\"", audit.NouvellesValeurs);
        Assert.DoesNotContain("Conduite", audit.NouvellesValeurs);
        Assert.Contains("\"Decision\":\"Passe\"", audit.AnciennesValeurs);
    }

    [Fact]
    public async Task Vider_un_choix_l_enregistre_comme_rien()
    {
        var monde = await CreerMondeAsync(Direction);
        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata)], Ct);

        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata, distinction: null, motif: "Distinction retirée par le conseil.")], Ct);

        var relue = Assert.Single(await Conseil.ObtenirDecisionsAsync(monde.ClasseId, monde.PeriodeId, Ct));
        Assert.Null(relue.Distinction);
        Assert.Equal("Distinction retirée par le conseil.", relue.MotifEcart);
    }

    [Fact]
    public async Task Sans_le_droit_de_generer_les_bulletins_rien_n_est_enregistre()
    {
        var monde = await CreerMondeAsync(Enseignant);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata)], Ct));

        Assert.Equal(GardeDroits.MessageRefus("enregistrer le conseil de classe"), erreur.Message);
        Assert.Empty(await LireLignesConseilAsync(monde.EtablissementId));
        Assert.Empty(await LireAuditAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Un_eleve_d_une_autre_classe_fait_tout_refuser_meme_les_lignes_valides()
    {
        var monde = await CreerMondeAsync(Direction);

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata), Saisie(monde.Zeinabou)], Ct));

        Assert.Equal("Cet élève n'est pas inscrit dans cette classe.", erreur.Message);
        Assert.Empty(await LireLignesConseilAsync(monde.EtablissementId));
        Assert.Empty(await LireAuditAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Une_classe_ou_une_periode_inconnue_est_refusee()
    {
        var monde = await CreerMondeAsync(Direction);

        var classe = await Assert.ThrowsAsync<DomainException>(() => Conseil.EnregistrerDecisionsAsync(Guid.NewGuid(), monde.PeriodeId, [Saisie(monde.Aminata)], Ct));
        var periode = await Assert.ThrowsAsync<DomainException>(() => Conseil.EnregistrerDecisionsAsync(monde.ClasseId, Guid.NewGuid(), [Saisie(monde.Aminata)], Ct));

        Assert.Equal("Classe introuvable.", classe.Message);
        Assert.Equal("Période introuvable.", periode.Message);
    }

    [Fact]
    public async Task Une_appreciation_generale_trop_longue_n_enregistre_rien()
    {
        var monde = await CreerMondeAsync(Direction);

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata), Saisie(monde.Boubacar, appreciation: new string('x', 301))], Ct));

        Assert.Equal("L'appréciation générale ne peut pas dépasser 300 caractères.", erreur.Message);
        Assert.Empty(await LireLignesConseilAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Deux_lignes_creees_par_deux_postes_se_lisent_comme_une_seule_la_plus_recente()
    {
        var monde = await CreerMondeAsync(Direction);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var ancienne = new DecisionConseilClasse(monde.EtablissementId, monde.Aminata, monde.ClasseId, monde.PeriodeId, "Mal", null, null, null, null, null, monde.UtilisateurId);
            var recente = new DecisionConseilClasse(monde.EtablissementId, monde.Aminata, monde.ClasseId, monde.PeriodeId, "Bien", null, null, null, null, null, monde.UtilisateurId);
            recente.Enregistrer("Bien", null, null, null, null, null, monde.UtilisateurId, DateTime.UtcNow.AddMinutes(5));
            contexte.DecisionsConseilClasse.AddRange(ancienne, recente);
            await contexte.SaveChangesAsync(Ct);
        }

        var relue = Assert.Single(await Conseil.ObtenirDecisionsAsync(monde.ClasseId, monde.PeriodeId, Ct));

        Assert.Equal("Bien", relue.Conduite);
    }

    [Fact]
    public async Task Le_conseil_d_une_periode_ne_se_melange_pas_avec_celui_d_une_autre()
    {
        var monde = await CreerMondeAsync(Direction);
        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId, [Saisie(monde.Aminata)], Ct);

        Assert.Empty(await Conseil.ObtenirDecisionsAsync(monde.ClasseId, Guid.NewGuid(), Ct));
        Assert.Empty(await Conseil.ObtenirDecisionsAsync(Guid.NewGuid(), monde.PeriodeId, Ct));
    }

    // =====================================================================================================
    // Les appréciations de matière
    // =====================================================================================================

    [Fact]
    public async Task Enregistrer_des_appreciations_les_cree_les_trace_et_les_relit()
    {
        var monde = await CreerMondeAsync(Enseignant);

        await Conseil.EnregistrerAppreciationsAsync(monde.MatiereId, monde.PeriodeId,
            [new AppreciationSaisie(monde.Aminata, "  Très bon travail. "), new AppreciationSaisie(monde.Boubacar, null)], Ct);

        var relues = await Conseil.ObtenirAppreciationsAsync(monde.PeriodeId, Ct);
        var aminata = Assert.Single(relues);
        Assert.Equal((monde.Aminata, monde.MatiereId, "Très bon travail."), (aminata.EleveId, aminata.MatiereId, aminata.Texte));
        // Un texte vide ne crée aucune ligne.
        Assert.Single(await LireLignesAppreciationsAsync(monde.EtablissementId));
        var audit = Assert.Single(await LireAuditAsync(monde.EtablissementId));
        Assert.Equal((ActionsAudit.Creation, nameof(AppreciationMatiere)), (audit.Action, audit.TypeEntite));
    }

    [Fact]
    public async Task Modifier_puis_effacer_une_appreciation_garde_la_ligne_et_trace_chaque_changement()
    {
        var monde = await CreerMondeAsync(Enseignant);
        await Conseil.EnregistrerAppreciationsAsync(monde.MatiereId, monde.PeriodeId, [new AppreciationSaisie(monde.Aminata, "Avant")], Ct);

        await Conseil.EnregistrerAppreciationsAsync(monde.MatiereId, monde.PeriodeId, [new AppreciationSaisie(monde.Aminata, "Après")], Ct);
        await Conseil.EnregistrerAppreciationsAsync(monde.MatiereId, monde.PeriodeId, [new AppreciationSaisie(monde.Aminata, "  ")], Ct);

        var ligne = Assert.Single(await LireLignesAppreciationsAsync(monde.EtablissementId));
        Assert.Equal(string.Empty, ligne.Texte);
        Assert.False(ligne.EstSupprime);
        Assert.Equal([ActionsAudit.Creation, ActionsAudit.Modification, ActionsAudit.Modification], (await LireAuditAsync(monde.EtablissementId)).Select(a => a.Action));
        Assert.Equal(string.Empty, Assert.Single(await Conseil.ObtenirAppreciationsAsync(monde.PeriodeId, Ct)).Texte);
    }

    [Fact]
    public async Task Enregistrer_la_meme_appreciation_ne_trace_rien()
    {
        var monde = await CreerMondeAsync(Enseignant);
        await Conseil.EnregistrerAppreciationsAsync(monde.MatiereId, monde.PeriodeId, [new AppreciationSaisie(monde.Aminata, "Bien")], Ct);

        await Conseil.EnregistrerAppreciationsAsync(monde.MatiereId, monde.PeriodeId, [new AppreciationSaisie(monde.Aminata, " Bien ")], Ct);

        Assert.Single(await LireAuditAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Sans_le_droit_de_saisir_des_notes_aucune_appreciation_n_est_enregistree()
    {
        var monde = await CreerMondeAsync([]);

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            Conseil.EnregistrerAppreciationsAsync(monde.MatiereId, monde.PeriodeId, [new AppreciationSaisie(monde.Aminata, "Bien")], Ct));

        Assert.Equal(GardeDroits.MessageRefus("enregistrer des appréciations"), erreur.Message);
        Assert.Empty(await LireLignesAppreciationsAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Une_appreciation_trop_longue_n_enregistre_aucune_des_autres()
    {
        var monde = await CreerMondeAsync(Enseignant);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Conseil.EnregistrerAppreciationsAsync(monde.MatiereId, monde.PeriodeId,
            [new AppreciationSaisie(monde.Aminata, "Bien"), new AppreciationSaisie(monde.Boubacar, new string('x', 201))], Ct));

        Assert.Equal("L'appréciation ne peut pas dépasser 200 caractères.", erreur.Message);
        Assert.Empty(await LireLignesAppreciationsAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Une_matiere_ou_une_periode_inconnue_est_refusee()
    {
        var monde = await CreerMondeAsync(Enseignant);

        var matiere = await Assert.ThrowsAsync<DomainException>(() =>
            Conseil.EnregistrerAppreciationsAsync(Guid.NewGuid(), monde.PeriodeId, [new AppreciationSaisie(monde.Aminata, "Bien")], Ct));
        var periode = await Assert.ThrowsAsync<DomainException>(() =>
            Conseil.EnregistrerAppreciationsAsync(monde.MatiereId, Guid.NewGuid(), [new AppreciationSaisie(monde.Aminata, "Bien")], Ct));

        Assert.Equal("Matière introuvable.", matiere.Message);
        Assert.Equal("Période introuvable.", periode.Message);
    }

    // =====================================================================================================
    // La note de conduite (spec 2026-11-06)
    // =====================================================================================================

    private static async Task DefinirConduiteParDefautAsync(Guid etablissementId, decimal? defaut)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = await contexte.Etablissements.SingleAsync(e => e.Id == etablissementId, Ct);
        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, defaut);
        await contexte.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task Une_baisse_de_conduite_est_enregistree_relue_et_tracee()
    {
        var monde = await CreerMondeAsync(Direction);
        await DefinirConduiteParDefautAsync(monde.EtablissementId, 18m);

        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId,
            [Saisie(monde.Aminata) with { NoteConduite = 14m, MotifConduite = "Exclusion de trois jours" }], Ct);

        var relue = Assert.Single(await Conseil.ObtenirDecisionsAsync(monde.ClasseId, monde.PeriodeId, Ct));
        Assert.Equal((14m, "Exclusion de trois jours"), (relue.NoteConduite, relue.MotifConduite));
        var audit = Assert.Single(await LireAuditAsync(monde.EtablissementId));
        Assert.Contains("NoteConduite", audit.NouvellesValeurs);
        Assert.Contains("Exclusion de trois jours", audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Une_note_de_conduite_au_dessus_du_defaut_n_enregistre_rien()
    {
        var monde = await CreerMondeAsync(Direction);
        await DefinirConduiteParDefautAsync(monde.EtablissementId, 18m);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId,
            [Saisie(monde.Aminata) with { NoteConduite = 19m, MotifConduite = "Exemplaire" }], Ct));

        Assert.Equal("La note de conduite doit être comprise entre 0 et 18.", erreur.Message);
        Assert.Empty(await LireLignesConseilAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Les_sanctions_de_la_periode_sont_comptees_par_eleve()
    {
        var monde = await CreerMondeAsync(Direction);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var typeIncident = new TypeIncident($"I{Guid.NewGuid():N}"[..10], "Bagarre", false, monde.EtablissementId);
            var typeSanction = new TypeSanction($"S{Guid.NewGuid():N}"[..10], "Retenue", false, monde.EtablissementId);
            contexte.TypesIncident.Add(typeIncident);
            contexte.TypesSanction.Add(typeSanction);
            var incident = new IncidentDisciplinaire(monde.EtablissementId, monde.Aminata, typeIncident.Id, new DateTime(2026, 10, 5));
            contexte.IncidentsDisciplinaires.Add(incident);
            contexte.Sanctions.AddRange(
                new Sanction(monde.EtablissementId, incident.Id, monde.Aminata, typeSanction.Id, new DateTime(2026, 10, 6)),
                new Sanction(monde.EtablissementId, incident.Id, monde.Aminata, typeSanction.Id, new DateTime(2027, 1, 10)),
                new Sanction(monde.EtablissementId, incident.Id, monde.Zeinabou, typeSanction.Id, new DateTime(2026, 10, 6)));
            await contexte.SaveChangesAsync(Ct);
        }

        var comptes = await Conseil.CompterSanctionsAsync(monde.ClasseId, monde.PeriodeId, Ct);

        Assert.Equal(1, comptes[monde.Aminata]);
        Assert.False(comptes.ContainsKey(monde.Boubacar));
        Assert.False(comptes.ContainsKey(monde.Zeinabou));
    }
}
