using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ParametresGeneralViewModel — onglet « Identité » (RAPPORT.md §93). Les cycles, les types d'enseignement et
/// le numéro d'agrément ont quitté ce ViewModel pour ParametresStructureViewModel (voir ParametresStructureViewModelTests) ;
/// restent ici : informations générales, documents officiels, logo, suivi des modifications, droits et échecs.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresGeneralViewModelTests : IDisposable
{
    // Les droits se lisent sur la session statique : chaque test repart d'un poste sans session ouverte.
    public ParametresGeneralViewModelTests() => SessionUtilisateur.Fermer();

    /// <summary>La session est un état statique partagé : on la referme après chaque test pour ne rien laisser aux suivants.</summary>
    public void Dispose() => SessionUtilisateur.Fermer();

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 300 && !condition(); i++) await Task.Delay(10);
    }

    private static async Task<(ParametresGeneralViewModel Vm, FauxEtablissement Etab)> CreerChargeAsync(Action<FauxEtablissement>? preparer = null)
    {
        var etab = new FauxEtablissement();
        preparer?.Invoke(etab);
        var vm = new ParametresGeneralViewModel(etab);
        await AttendreAsync(() => !vm.EstEnCoursChargementIdentite);
        return (vm, etab);
    }

    private static byte[] OctetsPng() => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

    private static void ConnecterAvec(params string[] permissions) =>
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Utilisateur Test", permissions);

    // ---------- Chargement ----------

    [Fact]
    public async Task Le_chargement_remplit_tous_les_champs_dont_la_region_et_le_secteur_en_lecture_seule()
    {
        var (vm, _) = await CreerChargeAsync();

        Assert.Equal("Complexe Scolaire Le Sahel", vm.NomEtablissement);
        Assert.Equal("Niamey", vm.Ville);
        Assert.Equal("Niamey", vm.Region);
        Assert.Equal("+22790000000", vm.Telephone);
        Assert.Equal("contact@sahel.ne", vm.Email);
        Assert.Equal("Amadou Sahel", vm.Signataire);
        Assert.Equal("Directeur", vm.FonctionSignataire);
        Assert.Equal("Privé", vm.SecteurLibelle);
        Assert.False(vm.SecteurEstPublic);
        Assert.Equal("Complexe Scolaire Le Sahel", vm.NomEtablissementEnregistre);
        Assert.False(vm.AChangementsNonEnregistres);
        Assert.False(vm.ChargementEchoue);
        Assert.True(vm.EstFormulaireModifiable);
    }

    [Fact]
    public async Task Un_echec_de_chargement_verrouille_le_formulaire_et_interdit_d_enregistrer_pour_ne_rien_ecraser()
    {
        var (vm, etab) = await CreerChargeAsync(e => e.EchecLecture = new DomainException("Établissement introuvable en local — synchronisez d'abord."));

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Établissement introuvable en local — synchronisez d'abord.", vm.ErreurChargement);
        Assert.False(vm.EstFormulaireModifiable);

        // Même si l'utilisateur tape un nom dans un formulaire resté vide, rien ne peut partir : sinon ville, téléphone,
        // email, signataire et logo existants seraient écrasés par des blancs.
        vm.NomEtablissement = "Nouveau nom";
        Assert.False(vm.EnregistrerIdentiteCommand.CanExecute(null));
        Assert.Empty(etab.Modifications);
    }

    [Fact]
    public async Task Reessayer_apres_un_echec_de_chargement_recharge_et_deverrouille_le_formulaire()
    {
        var (vm, etab) = await CreerChargeAsync(e => e.EchecLecture = new DomainException("Indisponible."));
        Assert.True(vm.ChargementEchoue);

        etab.EchecLecture = null;
        await vm.ReessayerChargementCommand.ExecuteAsync(null);

        Assert.False(vm.ChargementEchoue);
        Assert.Null(vm.ErreurChargement);
        Assert.Equal("Complexe Scolaire Le Sahel", vm.NomEtablissement);
        Assert.True(vm.EstFormulaireModifiable);
    }

    [Fact]
    public async Task Un_echec_de_chargement_inattendu_n_affiche_jamais_de_detail_technique()
    {
        var (vm, _) = await CreerChargeAsync(e => e.EchecLecture = new InvalidOperationException("SQLite Error 1: no such table: etablissement"));

        Assert.True(vm.ChargementEchoue);
        Assert.DoesNotContain("SQLite", vm.ErreurChargement);
        Assert.DoesNotContain("no such table", vm.ErreurChargement);
    }

    // ---------- Suivi des modifications ----------

    [Fact]
    public async Task Modifier_un_champ_active_le_suivi_et_revenir_a_la_valeur_d_origine_le_desactive()
    {
        var (vm, _) = await CreerChargeAsync();
        Assert.False(vm.EnregistrerIdentiteCommand.CanExecute(null));

        vm.Ville = "Zinder";
        Assert.True(vm.AChangementsNonEnregistres);
        Assert.True(vm.EnregistrerIdentiteCommand.CanExecute(null));
        Assert.True(vm.AnnulerModificationsCommand.CanExecute(null));

        vm.Ville = "Niamey";
        Assert.False(vm.AChangementsNonEnregistres);
        Assert.False(vm.EnregistrerIdentiteCommand.CanExecute(null));
    }

    [Fact]
    public async Task Les_espaces_autour_d_une_valeur_ne_comptent_pas_comme_une_modification()
    {
        var (vm, _) = await CreerChargeAsync();

        vm.Ville = "  Niamey  ";

        Assert.False(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Annuler_retablit_l_etat_enregistre_les_erreurs_et_le_logo()
    {
        var (vm, _) = await CreerChargeAsync();
        vm.Ville = "Zinder";
        vm.Email = "pas-un-email";
        vm.ChoisirLogo(OctetsPng());

        vm.AnnulerModificationsCommand.Execute(null);

        Assert.Equal("Niamey", vm.Ville);
        Assert.Equal("contact@sahel.ne", vm.Email);
        Assert.Null(vm.EmailErreur);
        Assert.Null(vm.LogoUrl);
        Assert.False(vm.AChangementsNonEnregistres);
    }

    // ---------- Validation vivante ----------

    [Fact]
    public async Task La_validation_est_immediate_champ_par_champ_sans_attendre_le_clic_sur_Enregistrer()
    {
        var (vm, _) = await CreerChargeAsync();

        vm.Email = "pas-un-email";
        Assert.Equal("Cette adresse email n'est pas valide (exemple : contact@ecole.ne).", vm.EmailErreur);
        Assert.Null(vm.NomEtablissementErreur);

        vm.Email = "contact@ecole.ne";
        Assert.Null(vm.EmailErreur);

        vm.NomEtablissement = "   ";
        Assert.Equal("Le nom de l'établissement est obligatoire.", vm.NomEtablissementErreur);

        vm.Telephone = "abc";
        Assert.NotNull(vm.TelephoneErreur);

        vm.Region = new string('x', 101);
        Assert.Equal("La région ne peut pas dépasser 100 caractères.", vm.RegionErreur);
    }

    // ---------- Enregistrement ----------

    [Fact]
    public async Task Enregistrer_transmet_les_champs_modifies_et_confirme_par_un_message_propre()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.NomEtablissement = "  Collège Moderne  ";
        vm.Ville = "Maradi";

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        var envoye = Assert.Single(etab.Modifications);
        Assert.Equal("Collège Moderne", envoye.Nom);
        Assert.Equal("Maradi", envoye.Ville);
        Assert.Equal("Les informations de l'établissement ont été enregistrées. Elles seront synchronisées avec le serveur automatiquement.", vm.MessageSuccesIdentite);
        Assert.Null(vm.MessageErreurIdentite);
        Assert.False(vm.AChangementsNonEnregistres);
        Assert.Equal("Collège Moderne", vm.NomEtablissementEnregistre);
    }

    [Fact]
    public async Task Enregistrer_conserve_la_region_qui_etait_auparavant_effacee_a_chaque_enregistrement()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.Ville = "Maradi";

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.Equal("Niamey", etab.DerniereModification!.Region);
    }

    [Fact]
    public async Task Enregistrer_envoie_le_numero_d_agrement_reellement_enregistre_au_moment_de_l_ecriture_sans_jamais_le_contredire()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.Ville = "Maradi";

        // L'agrément est défini (assistant de décisions définitives) APRÈS le chargement de l'écran.
        etab.Etablissement = etab.Etablissement with { NumeroAgrement = "MEP/A-2019-00214" };
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.Equal("MEP/A-2019-00214", etab.DerniereModification!.NumeroAgrement);
    }

    [Fact]
    public async Task Enregistrer_refuse_un_formulaire_invalide_sans_rien_envoyer()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.NomEtablissement = string.Empty;
        vm.Email = "pas-un-email";

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.Empty(etab.Modifications);
        Assert.Equal("Corrigez les champs signalés en rouge avant d'enregistrer.", vm.MessageErreurIdentite);
        Assert.Null(vm.MessageSuccesIdentite);
        Assert.True(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Un_echec_d_enregistrement_garde_les_saisies_et_explique_sans_detail_technique()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.Ville = "Maradi";
        etab.EchecEcriture = new InvalidOperationException("SQLite Error 5: 'database is locked'");

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.StartsWith("Les informations n'ont pas pu être enregistrées :", vm.MessageErreurIdentite);
        Assert.Contains("vous pouvez réessayer", vm.MessageErreurIdentite);
        Assert.DoesNotContain("SQLite", vm.MessageErreurIdentite);
        Assert.DoesNotContain("locked", vm.MessageErreurIdentite);
        Assert.Null(vm.MessageSuccesIdentite);
        Assert.Equal("Maradi", vm.Ville);
        Assert.True(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Reessayer_depuis_la_notification_relance_l_enregistrement()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.Ville = "Maradi";
        etab.EchecEcriture = new InvalidOperationException("SQLite Error 5: 'database is locked'");
        ServiceNotifications.Instance.Actives.Clear();

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        var notification = Assert.Single(ServiceNotifications.Instance.Actives, n => n.EstErreur);
        Assert.True(notification.PeutReessayer);

        etab.EchecEcriture = null;
        await notification.ReessayerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.MessageSuccesIdentite);
        Assert.False(vm.AChangementsNonEnregistres);
        ServiceNotifications.Instance.Actives.Clear();
    }

    [Fact]
    public async Task Un_refus_du_domaine_est_explique_avec_son_motif_en_langage_clair()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.Ville = "Maradi";
        etab.EchecEcriture = new DomainException("Seul un administrateur peut modifier les informations de l'établissement. Demandez-lui de le faire.");

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.Contains("Seul un administrateur peut modifier les informations de l'établissement.", vm.MessageErreurIdentite);
    }

    [Fact]
    public async Task Une_nouvelle_saisie_efface_le_message_de_succes_devenu_obsolete()
    {
        var (vm, _) = await CreerChargeAsync();
        vm.Ville = "Maradi";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        Assert.NotNull(vm.MessageSuccesIdentite);

        vm.Ville = "Agadez";

        Assert.Null(vm.MessageSuccesIdentite);
        Assert.True(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Le_texte_de_la_barre_depend_de_l_etat_modifications_succes_ou_echec()
    {
        var (vm, etab) = await CreerChargeAsync();
        Assert.False(vm.AfficherTexteModificationsEnAttente);

        vm.Ville = "Maradi";
        Assert.True(vm.AfficherTexteModificationsEnAttente);

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        Assert.False(vm.AfficherTexteModificationsEnAttente);

        vm.Ville = "Agadez";
        etab.EchecEcriture = new DomainException("Refusé.");
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        Assert.False(vm.AfficherTexteModificationsEnAttente);
    }

    // ---------- Logo ----------

    [Fact]
    public async Task Choisir_un_logo_le_met_en_attente_sans_rien_enregistrer()
    {
        var (vm, etab) = await CreerChargeAsync();

        vm.ChoisirLogo(OctetsPng());

        Assert.StartsWith("data:image/png;base64,", vm.LogoUrl);
        Assert.True(vm.LogoEnAttente);
        Assert.True(vm.AChangementsNonEnregistres);
        Assert.Empty(etab.Modifications);
        Assert.Null(vm.ErreurLogo);
    }

    [Fact]
    public async Task Choisir_un_logo_n_enregistre_pas_en_cachette_les_autres_champs_saisis()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.NomEtablissement = string.Empty; // saisie invalide, non enregistrée

        vm.ChoisirLogo(OctetsPng());

        Assert.Empty(etab.Modifications);
    }

    [Fact]
    public async Task Le_logo_en_attente_est_enregistre_avec_le_reste_du_formulaire()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.ChoisirLogo(OctetsPng());
        vm.Ville = "Maradi";

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        var envoye = Assert.Single(etab.Modifications);
        Assert.StartsWith("data:image/png;base64,", envoye.LogoUrl);
        Assert.Equal("Maradi", envoye.Ville);
        Assert.False(vm.LogoEnAttente);
    }

    [Fact]
    public async Task Un_fichier_qui_n_est_pas_une_image_est_refuse_meme_s_il_porte_une_extension_d_image()
    {
        var (vm, _) = await CreerChargeAsync();

        vm.ChoisirLogo("ceci est du texte renommé en logo.png"u8.ToArray());

        Assert.Null(vm.LogoUrl);
        Assert.Equal("Ce fichier n'est pas une image PNG, JPG ou WEBP valide. Choisissez une autre image.", vm.ErreurLogo);
        Assert.False(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Un_logo_trop_lourd_est_refuse_avec_sa_taille_et_la_limite()
    {
        var (vm, _) = await CreerChargeAsync();
        var gros = new byte[3 * 1024 * 1024];
        OctetsPng().CopyTo(gros, 0);

        vm.ChoisirLogo(gros);

        Assert.Null(vm.LogoUrl);
        Assert.Contains("trop lourde (3,0 Mo)", vm.ErreurLogo!.Replace('.', ','));
        Assert.Contains("2 Mo", vm.ErreurLogo);
    }

    [Fact]
    public async Task Une_erreur_de_logo_laisse_le_logo_actuel_intact()
    {
        var (vm, _) = await CreerChargeAsync(e => e.Etablissement = e.Etablissement with { LogoUrl = "data:image/png;base64,AAAA" });

        vm.ChoisirLogo("pas une image"u8.ToArray());

        Assert.Equal("data:image/png;base64,AAAA", vm.LogoUrl);
        Assert.NotNull(vm.ErreurLogo);
    }

    [Fact]
    public async Task Retirer_le_logo_est_mis_en_attente_puis_enregistre_avec_le_formulaire()
    {
        var (vm, etab) = await CreerChargeAsync(e => e.Etablissement = e.Etablissement with { LogoUrl = "data:image/png;base64,AAAA" });

        vm.RetirerLogoCommand.Execute(null);
        Assert.Null(vm.LogoUrl);
        Assert.True(vm.AChangementsNonEnregistres);
        Assert.Empty(etab.Modifications);

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        Assert.Null(etab.DerniereModification!.LogoUrl);
    }

    [Theory]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 }, "image/png")]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00 }, "image/jpeg")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0x10, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50 }, "image/webp")]
    [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 }, null)]
    [InlineData(new byte[] { 0x25, 0x50, 0x44, 0x46 }, null)]
    [InlineData(new byte[] { }, null)]
    public void Le_type_d_image_se_lit_dans_les_octets_du_fichier(byte[] octets, string? attendu)
    {
        Assert.Equal(attendu, ParametresGeneralViewModel.DetecterTypeImage(octets));
    }

    // ---------- Droits ----------

    [Fact]
    public async Task Sans_la_permission_de_modification_le_formulaire_est_en_lecture_seule()
    {
        ConnecterAvec("eleve.consulter", CodesPermission.EtablissementConsulter);

        var (vm, etab) = await CreerChargeAsync();
        vm.Ville = "Maradi";

        Assert.True(vm.EstEnLectureSeule);
        Assert.False(vm.EstAutorise);
        Assert.False(vm.EstFormulaireModifiable);
        Assert.False(vm.EnregistrerIdentiteCommand.CanExecute(null));
        Assert.Empty(etab.Modifications);
    }

    [Fact]
    public async Task Sans_permission_etablissement_le_chargement_est_refuse()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var (vm, etab) = await CreerChargeAsync();

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.ErreurChargement);
            Assert.True(vm.ChargementEchoue);
            Assert.Equal(0, etab.NombreLectures);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Avec_la_permission_de_modification_le_formulaire_est_modifiable()
    {
        ConnecterAvec(CodesPermission.EtablissementModifier, CodesPermission.EtablissementConsulter);

        var (vm, _) = await CreerChargeAsync();

        Assert.False(vm.EstEnLectureSeule);
        Assert.True(vm.EstFormulaireModifiable);
    }

    // ---------- Pays et mentions officielles (RAPPORT.md §127.10) ----------

    [Fact]
    public async Task Le_chargement_affiche_le_pays_ses_regions_et_les_mentions_officielles()
    {
        var (vm, _) = await CreerChargeAsync();

        Assert.Equal("Niger", vm.PaysLibelle);
        Assert.Equal(FauxEtablissement.RegionsNiger, vm.RegionsPays);
        Assert.Equal(["#E05206", "#FFFFFF", "#0DB02B"], vm.CouleursDrapeau);
        Assert.Equal("République du Niger", vm.IntituleEtat);
        Assert.Equal("RÉPUBLIQUE DU NIGER", vm.ApercuIntitule);
        Assert.Equal("D.R.E.S / Niamey", vm.DirectionRegionale);
        Assert.False(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Une_region_hors_de_la_liste_du_pays_est_acceptee_telle_quelle()
    {
        var (vm, etab) = await CreerChargeAsync();

        vm.Region = " Mirriah ";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.Null(vm.RegionErreur);
        Assert.Equal("Mirriah", etab.DerniereModification!.Region);
        Assert.Equal("D.R.E.S / Mirriah", vm.DirectionRegionale);
    }

    [Fact]
    public async Task Une_region_saisie_sans_respecter_la_casse_est_enregistree_avec_l_orthographe_de_la_liste()
    {
        var (vm, etab) = await CreerChargeAsync();

        vm.Region = "tillabéri";
        Assert.Null(vm.RegionErreur);
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.Equal("Tillabéri", etab.DerniereModification!.Region);
        Assert.Equal("Tillabéri", vm.Region);
        Assert.False(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Changer_de_region_met_a_jour_la_direction_regionale_proposee()
    {
        var (vm, _) = await CreerChargeAsync();

        vm.Region = "Tahoua";

        Assert.Equal("D.R.E.S / Tahoua", vm.DirectionRegionale);
    }

    [Fact]
    public async Task Une_direction_regionale_personnalisee_n_est_jamais_ecrasee_par_un_changement_de_region()
    {
        var (vm, _) = await CreerChargeAsync();
        vm.DirectionRegionale = "DREP / Niamey Commune II";

        vm.Region = "Tahoua";

        Assert.Equal("DREP / Niamey Commune II", vm.DirectionRegionale);
    }

    [Fact]
    public async Task L_intitule_de_l_etat_est_obligatoire_et_chaque_mention_a_sa_limite()
    {
        var (vm, etab) = await CreerChargeAsync();

        vm.IntituleEtat = "  ";
        vm.MinistereGeneral = new string('m', 251);
        vm.DirectionRegionale = new string('d', 101);
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.StartsWith("L'intitulé de l'État est obligatoire", vm.IntituleEtatErreur);
        Assert.Equal("Le ministère de l'enseignement général ne peut pas dépasser 250 caractères.", vm.MinistereGeneralErreur);
        Assert.Equal("La direction régionale ne peut pas dépasser 100 caractères.", vm.DirectionRegionaleErreur);
        Assert.Equal("Corrigez les champs signalés en rouge avant d'enregistrer.", vm.MessageErreurIdentite);
        Assert.Empty(etab.Modifications);
    }

    [Fact]
    public async Task Enregistrer_transmet_les_mentions_officielles_rognees()
    {
        var (vm, etab) = await CreerChargeAsync();
        vm.DeviseNationale = "  ";
        vm.MinistereProfessionnel = " Ministère de la Formation professionnelle ";

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        var mentions = etab.DerniereModification!.Mentions!;
        Assert.Equal("République du Niger", mentions.IntituleEtat);
        Assert.Null(mentions.DeviseNationale);
        Assert.Equal("Ministère de la Formation professionnelle", mentions.MinistereProfessionnel);
        Assert.Equal("D.R.E.S / Niamey", mentions.DirectionRegionale);
        Assert.NotNull(vm.MessageSuccesIdentite);
    }

    [Fact]
    public async Task Annuler_retablit_aussi_les_mentions_officielles()
    {
        var (vm, _) = await CreerChargeAsync();
        vm.IntituleEtat = string.Empty;
        vm.Region = "Zinder";

        vm.AnnulerModificationsCommand.Execute(null);

        Assert.Equal("République du Niger", vm.IntituleEtat);
        Assert.Equal("Niamey", vm.Region);
        Assert.Equal("D.R.E.S / Niamey", vm.DirectionRegionale);
        Assert.Null(vm.IntituleEtatErreur);
        Assert.False(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Sans_liste_de_regions_toute_region_est_acceptee()
    {
        var (vm, etab) = await CreerChargeAsync(e => e.Etablissement = e.Etablissement with { RegionsPays = [] });

        vm.Region = "Région du fleuve";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.Null(vm.RegionErreur);
        Assert.Equal("Région du fleuve", etab.DerniereModification!.Region);
    }

    // ---------- Couleur de la carte scolaire (RAPPORT.md §127.6-B) ----------

    [Fact]
    public async Task La_couleur_de_la_carte_se_choisit_parmi_les_douze_teintes_et_s_enregistre_avec_l_identite()
    {
        var (vm, etab) = await CreerChargeAsync(e => e.Etablissement = e.Etablissement with { CouleurCarte = "bleu-nuit" });

        Assert.Equal("bleu-nuit", vm.CouleurCarte);
        Assert.Equal(["Vert", "Pétrole", "Bleu roi", "Bleu nuit", "Indigo", "Violet", "Bordeaux", "Rouge", "Orange", "Or", "Terre", "Ardoise"],
            vm.ChoixTeintes.Select(t => t.Libelle));
        Assert.Equal("Bleu nuit", Assert.Single(vm.ChoixTeintes, t => t.EstChoisie).Libelle);
        Assert.False(vm.AChangementsNonEnregistres);

        vm.ChoisirTeinteCommand.Execute("bordeaux");
        Assert.True(vm.AChangementsNonEnregistres);
        Assert.Equal("Bordeaux", vm.TeinteCarteLibelle);

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        Assert.Equal("bordeaux", etab.DerniereModification!.CouleurCarte);
        Assert.False(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Une_couleur_hors_des_pastilles_est_ignoree_et_annuler_retablit_la_teinte_enregistree()
    {
        var (vm, _) = await CreerChargeAsync();
        Assert.Equal("vert", vm.CouleurCarte); // Aucune couleur enregistrée : le vert de la maquette.

        vm.ChoisirTeinteCommand.Execute("#FF00FF");
        Assert.Equal("vert", vm.CouleurCarte);
        Assert.False(vm.AChangementsNonEnregistres);

        vm.ChoisirTeinteCommand.Execute("indigo");
        vm.AnnulerModificationsCommand.Execute(null);
        Assert.Equal("vert", vm.CouleurCarte);
        Assert.False(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Sans_le_droit_de_modifier_l_identite_la_couleur_ne_change_pas()
    {
        ConnecterAvec(CodesPermission.EtablissementConsulter);
        var (vm, _) = await CreerChargeAsync();

        vm.ChoisirTeinteCommand.Execute("terre");

        Assert.Equal("vert", vm.CouleurCarte);
    }

    [Fact]
    public async Task Une_couleur_libre_saisie_s_applique_avec_apercu_et_s_enregistre()
    {
        var (vm, etab) = await CreerChargeAsync();
        Assert.Equal("#1F4D3A", vm.CouleurLibre);

        vm.CouleurLibre = "#C0392";
        Assert.NotNull(vm.CouleurLibreErreur); // incomplet : rien n'est appliqué
        Assert.Equal("vert", vm.CouleurCarte);

        vm.CouleurLibre = "#c0392b";
        Assert.Null(vm.CouleurLibreErreur);
        Assert.Equal("#C0392B", vm.CouleurCarte);
        Assert.Equal("Personnalisée (#C0392B)", vm.TeinteCarteLibelle);
        Assert.Equal("#FFFFFF", vm.TexteSurAccentCarte);
        Assert.Null(vm.ChoixTeintes.FirstOrDefault(t => t.EstChoisie));

        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        Assert.Equal("#C0392B", etab.DerniereModification!.CouleurCarte);
    }

    [Fact]
    public async Task Une_couleur_tres_claire_est_signalee_et_retablir_revient_au_vert()
    {
        var (vm, _) = await CreerChargeAsync();

        vm.CouleurLibre = "#FFF59D";
        Assert.NotNull(vm.MessageAjustementCouleur);
        Assert.Equal("#181F1C", vm.TexteSurAccentCarte);
        Assert.False(vm.EstCouleurParDefaut);

        vm.RetablirCouleurParDefautCommand.Execute(null);
        Assert.Equal("vert", vm.CouleurCarte);
        Assert.Equal("#1F4D3A", vm.CouleurLibre);
        Assert.Null(vm.MessageAjustementCouleur);
    }

    [Fact]
    public async Task Sans_le_droit_la_couleur_libre_est_refusee_avec_un_message()
    {
        ConnecterAvec(CodesPermission.EtablissementConsulter);
        var (vm, _) = await CreerChargeAsync();

        vm.CouleurLibre = "#C0392B";

        Assert.Equal("vert", vm.CouleurCarte);
        Assert.NotNull(vm.CouleurLibreErreur);
    }

    // ---------- Onglet Carte scolaire (RAPPORT.md §230) ----------

    [Fact]
    public async Task Une_teinte_ajoutee_au_nuancier_s_enregistre_en_code_et_sa_coche_reste_lisible()
    {
        var (vm, etab) = await CreerChargeAsync();

        vm.ChoisirTeinteCommand.Execute("#F2B705");

        var or = Assert.Single(vm.ChoixTeintes, t => t.EstChoisie);
        Assert.Equal("Or", or.Libelle);
        Assert.Equal("Or", vm.TeinteCarteLibelle);
        Assert.Equal("#181F1C", or.Coche); // coche foncée sur l'or, blanche sur le vert
        Assert.Equal("#FFFFFF", vm.ChoixTeintes[0].Coche);
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        Assert.Equal("#F2B705", etab.DerniereModification!.CouleurCarte);
    }

    [Fact]
    public async Task Les_couleurs_du_logo_sont_proposees_et_se_choisissent_comme_les_teintes()
    {
        var (vm, _) = await CreerChargeAsync();
        Assert.Empty(vm.CouleursDuLogo);
        Assert.StartsWith("Aucun logo", vm.MessageCouleursLogo);

        vm.LogoUrl = LogosDeTest.DeuxCouleurs();

        Assert.Equal(["#1F6F4A", "#C0392B"], vm.CouleursDuLogo.Select(c => c.Couleur));
        Assert.Equal("2 couleurs trouvées dans votre logo.", vm.MessageCouleursLogo);
        vm.ChoisirTeinteCommand.Execute("#C0392B");
        Assert.Equal("#C0392B", vm.CouleurCarte);
        Assert.Equal("#C0392B", Assert.Single(vm.CouleursDuLogo, c => c.EstChoisie).Couleur);

        vm.ChoisirTeinteCommand.Execute("#FF00FF"); // ni teinte ni couleur du logo : passe par « Autre couleur… »
        Assert.Equal("#C0392B", vm.CouleurCarte);
    }

    [Fact]
    public async Task Le_code_couleur_reste_cache_sauf_pour_une_couleur_libre_deja_enregistree()
    {
        var (vm, _) = await CreerChargeAsync();
        Assert.False(vm.SaisieCouleurLibreOuverte);
        vm.OuvrirSaisieCouleurLibreCommand.Execute(null);
        Assert.True(vm.SaisieCouleurLibreOuverte);

        var (libre, _) = await CreerChargeAsync(e => e.Etablissement = e.Etablissement with { CouleurCarte = "#123456" });
        Assert.True(libre.SaisieCouleurLibreOuverte);
        var (teinte, _) = await CreerChargeAsync(e => e.Etablissement = e.Etablissement with { CouleurCarte = "#F2B705" });
        Assert.False(teinte.SaisieCouleurLibreOuverte);
    }

    [Fact]
    public async Task Retablir_la_couleur_par_defaut_s_annule_depuis_la_notification()
    {
        var (vm, _) = await CreerChargeAsync();
        ServiceNotifications.Instance.Actives.Clear();
        try
        {
            vm.ChoisirTeinteCommand.Execute("bordeaux");
            vm.RetablirCouleurParDefautCommand.Execute(null);
            Assert.Equal("vert", vm.CouleurCarte);

            var notification = ServiceNotifications.Instance.Actives.Last(n => n.Message == "Couleur par défaut rétablie.");
            Assert.True(notification.PeutAnnuler);
            await notification.AnnulerCommand.ExecuteAsync(null);
            Assert.Equal("bordeaux", vm.CouleurCarte);
        }
        finally { ServiceNotifications.Instance.Actives.Clear(); }
    }

    [Fact]
    public async Task L_apercu_est_la_vraie_carte_avec_la_saisie_en_cours_et_les_eleves_pieges()
    {
        var (vm, _) = await CreerChargeAsync();
        var carte = Assert.IsType<GenieSoft.Client.ViewModels.Documents.DocumentCarteScolaire>(vm.CarteApercu);
        Assert.Null(vm.RefusApercu);
        Assert.Equal("#1F4D3A", carte.Accent);
        Assert.NotNull(carte.Photo);
        Assert.True(carte.AUnePastille); // pas de logo : les initiales

        vm.ChoisirTeinteCommand.Execute("bordeaux");
        vm.LogoUrl = LogosDeTest.DeuxCouleurs();
        vm.LogoCarteEnFiligrane = false;
        vm.NomEtablissement = "Lycée d'essai de Maradi";

        Assert.Equal("#7A1F35", vm.CarteApercu!.Accent);
        Assert.True(vm.CarteApercu.AUnLogoEnTete);
        Assert.False(vm.CarteApercu.AUnFiligrane);
        Assert.Contains("ESSAI", vm.CarteApercu.NomEcole.ToUpperInvariant());

        vm.EleveApercu = ElevesApercuCarte.NomLong;
        Assert.Contains("ABDOURAHAMANE", string.Join(" ", vm.CarteApercu!.Lignes.Select(l => l.Premier.Valeur.Avant)).ToUpperInvariant());

        vm.EleveApercu = ElevesApercuCarte.SansPhoto;
        Assert.Null(vm.CarteApercu!.Photo);

        // §231 : le 4e élève n'a pas de matricule ; sa carte s'établit, sans « N° » sous la photo.
        vm.EleveApercu = ElevesApercuCarte.SansMatricule;
        Assert.Equal(string.Empty, vm.CarteApercu!.Numero);
    }

    [Fact]
    public async Task Enregistrer_seulement_le_style_de_la_carte_le_dit()
    {
        var (vm, _) = await CreerChargeAsync();

        vm.ChoisirTeinteCommand.Execute("terre");
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        Assert.Equal("Carte scolaire enregistrée. Les prochaines cartes auront ce style.", vm.MessageSuccesIdentite);

        vm.Ville = "Zinder";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);
        Assert.StartsWith("Les informations de l'établissement ont été enregistrées.", vm.MessageSuccesIdentite);
    }
}
