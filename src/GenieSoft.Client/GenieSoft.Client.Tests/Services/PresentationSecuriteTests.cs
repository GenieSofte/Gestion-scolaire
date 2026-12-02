using System;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.JournalAudit;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Fonctions pures de présentation de « Compte et sécurité » (RAPPORT.md §102) : libellés lisibles du journal d'audit, détail « ancien → nouveau », dates relatives, ligne d'un poste.
/// Aucune base, aucune horloge : l'instant présent est toujours fourni.</summary>
public class PresentationSecuriteTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 15, 14, 0, 0, DateTimeKind.Utc);

    /// <summary>« 45 000 FCFA » : MontantsFcfa écrit des espaces INSÉCABLES (un montant ne se coupe pas en fin de ligne).</summary>
    private static string F(decimal montant) => MontantsFcfa.Formater(montant);

    // ---------- Libellés du journal ----------

    [Theory]
    [InlineData("creation", "Création", VarianteBadgeAudit.Success)]
    [InlineData("modification", "Modification", VarianteBadgeAudit.Info)]
    [InlineData("archivage", "Archivage", VarianteBadgeAudit.Warn)]
    [InlineData("annulation", "Annulation", VarianteBadgeAudit.Warn)]
    [InlineData("restauration", "Restauration", VarianteBadgeAudit.Success)]
    [InlineData("changement_mot_de_passe", "Mot de passe changé", VarianteBadgeAudit.Info)]
    [InlineData("reinitialisation_mot_de_passe", "Mot de passe réinitialisé", VarianteBadgeAudit.Warn)]
    [InlineData("activation_compte", "Compte activé", VarianteBadgeAudit.Success)]
    [InlineData("desactivation_compte", "Compte désactivé", VarianteBadgeAudit.Warn)]
    [InlineData("changement_role", "Rôle modifié", VarianteBadgeAudit.Info)]
    [InlineData("activation_cycle", "Cycle activé", VarianteBadgeAudit.Info)]
    [InlineData("activation_type_enseignement", "Type d'enseignement activé", VarianteBadgeAudit.Info)]
    [InlineData("definition_numero_agrement", "Numéro d'agrément défini", VarianteBadgeAudit.Info)]
    public void Chaque_action_connue_a_son_libelle_et_sa_couleur(string code, string libelle, VarianteBadgeAudit variante)
    {
        Assert.Equal((libelle, variante), LibellesAudit.Action(code));
    }

    [Fact]
    public void Toutes_les_actions_du_catalogue_du_domaine_ont_un_libelle()
    {
        var codes = typeof(GenieSoft.Domain.Common.ActionsAudit).GetFields().Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).ToList();

        Assert.All(codes, code => Assert.Contains(code, LibellesAudit.ActionsConnues.Select(a => a.Code)));
    }

    [Theory]
    [InlineData("code_inconnu", "Code inconnu")]
    [InlineData("MotDePasse", "Mot de passe")]
    [InlineData("", "—")]
    [InlineData(null, "—")]
    public void Un_code_inconnu_est_humanise_jamais_perdu_et_reste_neutre(string? code, string attendu)
    {
        var (libelle, variante) = LibellesAudit.Action(code);

        Assert.Equal(attendu, libelle);
        Assert.Equal(VarianteBadgeAudit.Neutral, variante);
    }

    [Theory]
    [InlineData("frais", "Frais de scolarité")]
    [InlineData("academique", "Académique")]
    [InlineData("etablissement", "Établissement")]
    [InlineData("utilisateur", "Utilisateurs")]
    [InlineData("paiement", "Paiements")]
    [InlineData("recu", "Reçus")]
    [InlineData("depense", "Dépenses")]
    [InlineData("nouveau_module", "Nouveau module")]
    [InlineData(null, "—")]
    [InlineData("  ", "—")]
    public void Chaque_module_est_traduit(string? code, string attendu)
    {
        Assert.Equal(attendu, LibellesAudit.Module(code));
    }

    [Theory]
    [InlineData("GrilleTarifaire", "Tarif")]
    [InlineData("TypeFrais", "Type de frais")]
    [InlineData("Utilisateur", "Compte utilisateur")]
    [InlineData("EtablissementCycleActif", "Cycle de l'établissement")]
    [InlineData("ModeleInconnu", "Modele inconnu")]
    [InlineData(null, "—")]
    public void Chaque_entite_est_traduite(string? code, string attendu)
    {
        Assert.Equal(attendu, LibellesAudit.Entite(code));
    }

    [Fact]
    public void La_recherche_traduit_un_terme_lu_en_codes_stockes_sans_tenir_compte_de_la_casse_ni_des_accents()
    {
        Assert.Equal(["changement_mot_de_passe", "reinitialisation_mot_de_passe", "reinitialisation_par_support", "reouverture_refusee"], LibellesAudit.ActionsCorrespondant("MOT DE PASSE").OrderBy(c => c));
        Assert.Equal(["frais"], LibellesAudit.ModulesCorrespondant("scolarite"));
        Assert.Contains("GrilleTarifaire", LibellesAudit.EntitesCorrespondant("tarif"));
        Assert.Empty(LibellesAudit.ActionsCorrespondant("   "));
        Assert.Empty(LibellesAudit.ActionsCorrespondant(null));
        Assert.Empty(LibellesAudit.ModulesCorrespondant("zzz-introuvable"));
    }

    // ---------- Détail « ancien → nouveau » ----------

    [Fact]
    public void Un_detail_de_modification_montre_le_contexte_puis_ce_qui_a_change()
    {
        var detail = LibellesAudit.Detail(
            "Type=Scolarité;Periode=Annuel;Niveau=6ème;Montant=45000",
            "Type=Scolarité;Periode=Annuel;Niveau=6ème;Montant=50000");

        Assert.Equal($"Type : Scolarité · Période : Annuel · Niveau : 6ème · Montant : {F(45000m)} → {F(50000m)}", detail);
    }

    [Fact]
    public void Un_detail_de_creation_ne_montre_que_les_nouvelles_valeurs()
    {
        Assert.Equal("Nom : Cantine", LibellesAudit.Detail(null, "Nom=Cantine"));
        Assert.Equal("Compte : mtraore · Nom : Moussa Traoré · Rôle : Comptable", LibellesAudit.Detail(null, "Utilisateur=mtraore;Nom=Moussa Traoré;Role=Comptable"));
    }

    [Fact]
    public void Un_detail_d_archivage_montre_ce_qui_a_ete_archive()
    {
        Assert.Equal("Libellé : Annuel", LibellesAudit.Detail("Libelle=Annuel", null));
    }

    [Fact]
    public void Sans_valeur_le_detail_est_un_tiret()
    {
        Assert.Equal("—", LibellesAudit.Detail(null, null));
        Assert.Equal("—", LibellesAudit.Detail("  ", ""));
    }

    [Fact]
    public void Les_booleens_se_lisent_oui_ou_non_et_les_reglages_ont_leurs_libelles()
    {
        var detail = LibellesAudit.Detail(
            "Seuil=10;DelaiJustificationJours=5;CapaciteMaxClasse=60;BlocageBulletinSiImpaye=False",
            "Seuil=10;DelaiJustificationJours=5;CapaciteMaxClasse=60;BlocageBulletinSiImpaye=True");

        Assert.Equal(
            "Seuil de passage : 10 · Délai de justification (jours) : 5 · Capacité maximale par classe : 60 · Bulletin bloqué si impayé : Non → Oui", detail);
    }

    [Fact]
    public void Un_nouvel_attribut_apparait_comme_contexte_et_un_format_inattendu_n_est_jamais_perdu_ni_ne_leve()
    {
        Assert.Equal("Nom : B · Pays : Niger", LibellesAudit.Detail("Nom=B", "Nom=B;Pays=Niger"));
        Assert.Equal("Valeur : texte libre sans égal", LibellesAudit.Detail(null, "texte libre sans égal"));
        Assert.Equal("Nom : —", LibellesAudit.Detail(null, "Nom="));
        Assert.Equal("Montant : n'importe quoi", LibellesAudit.Detail(null, "Montant=n'importe quoi"));
    }

    // ---------- Détail au format JSON (correctif du 2026-10-17, remplace « Clé=Valeur;... ») ----------

    [Fact]
    public void Un_detail_de_modification_au_format_json_montre_le_contexte_puis_ce_qui_a_change()
    {
        var detail = LibellesAudit.Detail(
            """{"Type":"Scolarité","Periode":"Annuel","Niveau":"6ème","Montant":45000}""",
            """{"Type":"Scolarité","Periode":"Annuel","Niveau":"6ème","Montant":50000}""");

        Assert.Equal($"Type : Scolarité · Période : Annuel · Niveau : 6ème · Montant : {F(45000m)} → {F(50000m)}", detail);
    }

    [Fact]
    public void Un_detail_de_creation_au_format_json_ne_montre_que_les_nouvelles_valeurs()
    {
        Assert.Equal("Nom : Cantine", LibellesAudit.Detail(null, """{"Nom":"Cantine"}"""));
        Assert.Equal(
            "Compte : mtraore · Nom : Moussa Traoré · Rôle : Comptable",
            LibellesAudit.Detail(null, """{"Utilisateur":"mtraore","Nom":"Moussa Traoré","Role":"Comptable"}"""));
    }

    [Fact]
    public void Les_booleens_json_se_lisent_oui_ou_non()
    {
        var detail = LibellesAudit.Detail(
            """{"CompteCommeActif":false}""", """{"CompteCommeActif":true}""");

        Assert.Equal("Compte comme actif : Non → Oui", detail);
    }

    // ---------- Dates relatives ----------

    [Theory]
    [InlineData(0, "à l'instant")]
    [InlineData(30, "à l'instant")]
    [InlineData(60, "il y a 1 min")]
    [InlineData(59 * 60, "il y a 59 min")]
    [InlineData(3600, "il y a 1 h")]
    [InlineData(23 * 3600, "il y a 23 h")]
    [InlineData(24 * 3600, "hier")]
    [InlineData(47 * 3600, "hier")]
    [InlineData(48 * 3600, "il y a 2 jours")]
    [InlineData(9 * 24 * 3600, "il y a 9 jours")]
    [InlineData(-300, "à l'instant")]
    public void Les_ecarts_se_disent_en_langage_courant(int secondesAvant, string attendu)
    {
        Assert.Equal(attendu, DatesRelatives.Depuis(Maintenant.AddSeconds(-secondesAvant), Maintenant));
    }

    [Fact]
    public void Une_date_de_kind_inconnu_est_lue_comme_utc_et_l_absolue_est_en_heure_locale()
    {
        var sansKind = DateTime.SpecifyKind(Maintenant.AddHours(-2), DateTimeKind.Unspecified);

        Assert.Equal("il y a 2 h", DatesRelatives.Depuis(sansKind, Maintenant));
        Assert.Equal(Maintenant.AddHours(-2).ToLocalTime().ToString("dd/MM/yyyy HH:mm"), DatesRelatives.Absolue(sansKind));
    }

    // ---------- Ligne d'un poste ----------

    private static AppareilApiDto Poste(
        DateTime? sync = null, StatutLicenceAppareil? statut = null, DateTime? debutAttente = null, bool copie = false, bool cePoste = false, string type = "Desktop") =>
        new(Guid.NewGuid(), "DESKTOP-4F8K2L1", type, sync, statut, debutAttente, copie, cePoste);

    [Fact]
    public void Un_poste_autorise_est_vert_et_se_lit_en_francais()
    {
        var ligne = LignePoste.Depuis(Poste(statut: StatutLicenceAppareil.Autorise), Maintenant);

        Assert.Equal("Autorisé", ligne.StatutTexte);
        Assert.True(ligne.StatutEstSucces);
        Assert.True(ligne.AStatut);
    }

    [Fact]
    public void Un_poste_refuse_est_rouge_et_renvoie_au_support()
    {
        var ligne = LignePoste.Depuis(Poste(statut: StatutLicenceAppareil.Refuse), Maintenant);

        Assert.Equal("Refusé — contactez le support", ligne.StatutTexte);
        Assert.True(ligne.StatutEstDanger);
    }

    [Fact]
    public void Un_poste_en_attente_dans_son_delai_de_grace_donne_l_echeance()
    {
        var ligne = LignePoste.Depuis(Poste(statut: StatutLicenceAppareil.EnAttente, debutAttente: Maintenant.AddHours(-10)), Maintenant);

        var echeance = Maintenant.AddHours(62).ToLocalTime();
        Assert.Equal($"En attente de validation (jusqu'au {echeance:dd/MM à HH:mm})", ligne.StatutTexte);
        Assert.True(ligne.StatutEstAvertissement);
    }

    [Fact]
    public void Un_poste_en_attente_au_dela_du_delai_de_grace_est_rouge()
    {
        var ligne = LignePoste.Depuis(Poste(statut: StatutLicenceAppareil.EnAttente, debutAttente: Maintenant.AddHours(-80)), Maintenant);

        Assert.Equal("En attente de validation — délai dépassé, contactez le support", ligne.StatutTexte);
        Assert.True(ligne.StatutEstDanger);
    }

    [Fact]
    public void Sans_statut_fiable_aucun_statut_n_est_affiche()
    {
        var ligne = LignePoste.Depuis(Poste(statut: null), Maintenant);

        Assert.Null(ligne.StatutTexte);
        Assert.False(ligne.AStatut);
        Assert.Contains("Statut de licence non communiqué", ligne.NomAccessible);
    }

    [Fact]
    public void Un_poste_jamais_synchronise_se_dit_et_n_est_pas_en_retard()
    {
        var ligne = LignePoste.Depuis(Poste(sync: null), Maintenant);

        Assert.Equal("Jamais synchronisé", ligne.SynchroTexte);
        Assert.False(ligne.EstEnRetard);
    }

    [Fact]
    public void La_fraicheur_donne_le_relatif_et_l_absolu()
    {
        var sync = Maintenant.AddHours(-2);

        var ligne = LignePoste.Depuis(Poste(sync: sync), Maintenant);

        Assert.Equal($"Synchronisé il y a 2 h · {sync.ToLocalTime():dd/MM/yyyy HH:mm}", ligne.SynchroTexte);
        Assert.False(ligne.EstEnRetard);
    }

    [Theory]
    [InlineData(6, false)]
    [InlineData(7, false)]
    [InlineData(8, true)]
    [InlineData(30, true)]
    public void Un_poste_silencieux_depuis_plus_d_une_semaine_est_signale(int jours, bool enRetard)
    {
        var ligne = LignePoste.Depuis(Poste(sync: Maintenant.AddDays(-jours)), Maintenant);

        Assert.Equal(enRetard, ligne.EstEnRetard);
    }

    [Fact]
    public void Une_copie_detectee_est_signalee_avec_un_texte_dedie()
    {
        var ligne = LignePoste.Depuis(Poste(copie: true), Maintenant);

        Assert.True(ligne.ACopie);
        Assert.Contains("copie de ce poste a été détectée", ligne.CopieTexte);
        Assert.False(LignePoste.Depuis(Poste(copie: false), Maintenant).ACopie);
    }

    [Theory]
    [InlineData("Desktop", "Ordinateur")]
    [InlineData("desktop", "Ordinateur")]
    [InlineData("Android", "Android")]
    [InlineData("", "Poste")]
    public void Le_type_technique_est_traduit(string type, string attendu)
    {
        Assert.Equal(attendu, LignePoste.Depuis(Poste(type: type), Maintenant).TypeTexte);
    }

    [Fact]
    public void Le_poste_courant_est_annonce_aux_lecteurs_d_ecran()
    {
        var courant = LignePoste.Depuis(Poste(cePoste: true, statut: StatutLicenceAppareil.Autorise), Maintenant);
        var autre = LignePoste.Depuis(Poste(cePoste: false), Maintenant);

        Assert.StartsWith("Ce poste : DESKTOP-4F8K2L1", courant.NomAccessible);
        Assert.StartsWith("Poste DESKTOP-4F8K2L1", autre.NomAccessible);
        Assert.True(courant.EstCePoste);
    }

    // ---------- Ligne du journal ----------

    private static JournalAuditEntreeApiDto Entree(DateTime quand, string nom = "Aminata Souleymane") =>
        new(Guid.NewGuid(), quand, nom, "modification", "frais", "GrilleTarifaire", Guid.NewGuid(), "Montant=1000", "Montant=2000");

    [Fact]
    public void Une_entree_d_aujourd_hui_et_d_hier_se_lit_en_langage_courant_et_une_ancienne_avec_sa_date()
    {
        var maintenantLocal = DateTime.Now;

        Assert.StartsWith("Aujourd'hui, ", EntreeJournalLigne.Depuis(Entree(DateTime.UtcNow), maintenantLocal).Horodatage);
        Assert.StartsWith("Hier, ", EntreeJournalLigne.Depuis(Entree(DateTime.UtcNow.AddDays(-1)), maintenantLocal).Horodatage);
        Assert.Matches(@"^\d{2}/\d{2}/\d{4} \d{2}:\d{2}$", EntreeJournalLigne.Depuis(Entree(DateTime.UtcNow.AddDays(-5)), maintenantLocal).Horodatage);
    }

    [Fact]
    public void La_date_complete_est_en_heure_locale_avec_les_secondes()
    {
        var quand = new DateTime(2026, 10, 15, 8, 14, 9, DateTimeKind.Utc);

        var ligne = EntreeJournalLigne.Depuis(Entree(quand), DateTime.Now);

        Assert.Equal(quand.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss"), ligne.HorodatageComplet);
    }

    [Theory]
    [InlineData("Aminata Souleymane", "AS")]
    [InlineData("Moussa", "M")]
    [InlineData("Jean Pierre de la Fontaine", "JF")]
    [InlineData("  ", "?")]
    public void Les_initiales_sont_calculees_sans_lever(string nom, string attendu)
    {
        Assert.Equal(attendu, EntreeJournalLigne.Depuis(Entree(DateTime.UtcNow, nom), DateTime.Now).Initiales);
    }

    [Fact]
    public void Une_entree_est_lisible_en_entier_par_un_lecteur_d_ecran()
    {
        var ligne = EntreeJournalLigne.Depuis(Entree(DateTime.UtcNow), DateTime.Now);

        Assert.Contains("Aminata Souleymane : Modification, Tarif, Frais de scolarité.", ligne.NomAccessible);
        Assert.Contains($"Montant : {F(1000m)} → {F(2000m)}", ligne.NomAccessible);
    }
}
