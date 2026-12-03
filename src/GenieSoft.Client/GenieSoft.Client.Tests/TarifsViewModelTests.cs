using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Section « Tarifs » de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1) : la matrice niveaux × types de frais pour la période choisie, l'édition
/// en ligne d'une case, la saisie en lot, la copie entre niveaux, la conversion des anciens tarifs, les droits et les messages.</summary>
[Collection("État applicatif statique séquentiel")]
public class TarifsViewModelTests : IDisposable
{
    public TarifsViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static string F(decimal montant) => MontantsFcfa.Formater(montant);

    private static async Task<(CadreFrais Cadre, TarifsViewModel Vm)> CreerAsync(Action<CadreFrais>? preparer = null)
    {
        var cadre = CadreFrais.AvecDonnees();
        preparer?.Invoke(cadre);
        var vm = cadre.CreerTarifs();
        await vm.ChargerAsync();
        return (cadre, vm);
    }

    private static CelluleTarif Cellule(TarifsViewModel vm, string niveau, string type) =>
        vm.Lignes.Single(l => l.NiveauNom == niveau).Cellules.Single(c => c.TypeNom == type);

    private static Task Valider(CelluleTarif cellule) => ((IAsyncRelayCommand)cellule.ValiderCommand).ExecuteAsync(null);

    /// <summary>Ouvre la saisie d'une case, tape le texte et valide — comme l'utilisateur.</summary>
    private static async Task<CelluleTarif> Saisir(TarifsViewModel vm, string niveau, string type, string texte)
    {
        var cellule = Cellule(vm, niveau, type);
        cellule.CommencerCommand.Execute(null);
        cellule.Brouillon = texte;
        await Valider(cellule);
        return cellule;
    }

    // Finances, Travail 2 : frais.parametrer s'ajoute toujours ; seul le droit de la route varie d'un test à l'autre.
    private static void OuvrirSession(params string[] permissions) =>
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Utilisateur", [.. permissions, CodesPermission.FraisParametrer]);

    // ---------- La matrice ----------

    [Fact]
    public async Task La_matrice_a_une_ligne_par_niveau_et_une_colonne_par_type_dans_l_ordre_attendu()
    {
        var (_, vm) = await CreerAsync();

        Assert.Equal(["CP", "5ème", "6ème", "Seconde"], vm.Lignes.Select(l => l.NiveauNom));
        Assert.Equal(["Primaire", "Collège", "Collège", "Lycée"], vm.Lignes.Select(l => l.CycleTexte));
        Assert.Equal(["Inscription", "Scolarité"], vm.Colonnes.Select(c => c.Nom));
        Assert.All(vm.Lignes, l => Assert.Equal(["Inscription", "Scolarité"], l.Cellules.Select(c => c.TypeNom)));
        Assert.Equal(["Annuel", "Trimestre 1"], vm.Periodes.Select(p => p.Libelle));
        Assert.True(vm.Periodes[0].EstSelectionnee);
        Assert.False(vm.Periodes[1].EstSelectionnee);
        Assert.Equal("Annuel", vm.PeriodeNom);
        Assert.True(vm.MatriceDisponible);
        Assert.False(vm.AfficherChoixTypeEnseignement);
        Assert.Equal(200 + (2 * 150), vm.LargeurMatrice);
    }

    [Fact]
    public async Task Les_montants_existants_remplissent_les_cases_et_la_couverture_compte_les_cases_vides()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Cp, 30000m);
        });

        var rempli = Cellule(vm, "6ème", "Scolarité");
        var vide = Cellule(vm, "6ème", "Inscription");

        Assert.True(rempli.ADesTarif);
        Assert.Equal(F(45000m), rempli.MontantTexte);
        Assert.Equal("Modifier", rempli.ActionTexte);
        Assert.False(vide.ADesTarif);
        Assert.Equal("+", vide.MontantTexte);
        Assert.Equal("Ajouter", vide.ActionTexte);
        Assert.Equal("6 cases sans tarif sur 8 pour « Annuel ». Cliquez sur « + » pour les définir.", vm.CouvertureTexte);
        Assert.True(vm.CouvertureIncomplete);
        Assert.False(vm.CouvertureComplete);
        var ligne = vm.Lignes.Single(l => l.NiveauNom == "6ème");
        Assert.Equal(1, ligne.NombreAvecTarif);
        Assert.Equal("1 sans tarif", ligne.ResumeTexte);
        Assert.False(ligne.ATousLesTarifs);
    }

    [Fact]
    public async Task Quand_chaque_case_a_un_tarif_le_bandeau_le_dit_et_une_case_manquante_est_au_singulier()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            foreach (var niveau in new[] { c.Cp, c.Cinquieme, c.Sixieme, c.Seconde })
            {
                c.Grilles.Ajouter(c.Scolarite, c.Annuel, niveau, 40000m);
                c.Grilles.Ajouter(c.Inscription, c.Annuel, niveau, 20000m);
            }
        });

        Assert.True(vm.CouvertureComplete);
        Assert.False(vm.CouvertureIncomplete);
        Assert.Equal("Tous les niveaux ont un tarif pour « Annuel ».", vm.CouvertureTexte);
        Assert.All(vm.Lignes, l => Assert.Equal("Complet", l.ResumeTexte));

        cadre.Grilles.Archivees.Add(Guid.Empty);
        cadre.Grilles.Grilles.RemoveAll(g => g.NiveauClasseNom == "CP" && g.TypeFraisNom == "Inscription");
        await vm.ChargerAsync();

        Assert.Equal("1 case sans tarif sur 8 pour « Annuel ». Cliquez sur « + » pour la définir.", vm.CouvertureTexte);
    }

    [Fact]
    public async Task Choisir_une_autre_periode_affiche_ses_montants_sans_relire_les_donnees()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Trimestre1, c.Sixieme, 15000m));
        Assert.False(Cellule(vm, "6ème", "Scolarité").ADesTarif);
        var lectures = cadre.Types.NombreLectures;

        vm.Periodes[1].SelectionnerCommand.Execute(null);

        Assert.Equal("Trimestre 1", vm.PeriodeNom);
        Assert.True(vm.Periodes[1].EstSelectionnee);
        Assert.False(vm.Periodes[0].EstSelectionnee);
        Assert.Equal(F(15000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
        Assert.Equal(lectures, cadre.Types.NombreLectures);
    }

    [Fact]
    public async Task Un_type_ou_une_periode_archive_n_apparait_ni_en_colonne_ni_en_pastille()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            c.Types.Ajouter("Transport", archive: true);
            c.Periodes.Ajouter("Mensuel", archive: true);
        });

        Assert.DoesNotContain(vm.Colonnes, c => c.Nom == "Transport");
        Assert.DoesNotContain(vm.Periodes, p => p.Libelle == "Mensuel");
    }

    [Fact]
    public async Task La_periode_et_la_vue_choisies_survivent_a_un_rechargement()
    {
        var (_, vm) = await CreerAsync();
        vm.Periodes[1].SelectionnerCommand.Execute(null);

        await vm.ChargerAsync();

        Assert.Equal("Trimestre 1", vm.PeriodeNom);
        Assert.True(vm.Periodes[1].EstSelectionnee);
    }

    [Fact]
    public async Task Une_periode_archivee_entre_temps_fait_revenir_a_la_premiere_periode_active()
    {
        var (cadre, vm) = await CreerAsync();
        vm.Periodes[1].SelectionnerCommand.Execute(null);
        await cadre.Periodes.ArchiverPeriodeFraisAsync(cadre.Trimestre1.Id, TestContext.Current.CancellationToken);

        await vm.ChargerAsync();

        Assert.Equal("Annuel", vm.PeriodeNom);
    }

    // ---------- États vides, chargement ----------

    [Fact]
    public async Task Sans_niveau_la_matrice_n_est_pas_disponible_et_l_ecran_le_dit()
    {
        var cadre = new CadreFrais();
        cadre.Types.Ajouter("Scolarité");
        cadre.Periodes.Ajouter("Annuel");
        var vm = cadre.CreerTarifs();
        await vm.ChargerAsync();

        Assert.True(vm.AucunNiveau);
        Assert.False(vm.AucunType);
        Assert.False(vm.AucunePeriode);
        Assert.False(vm.MatriceDisponible);
        Assert.Empty(vm.Lignes);
    }

    [Fact]
    public async Task Sans_type_ou_sans_periode_l_ecran_dit_lequel_manque()
    {
        var cadre = new CadreFrais();
        cadre.AjouterNiveau("6ème", CycleApi.College);
        var vm = cadre.CreerTarifs();
        await vm.ChargerAsync();

        Assert.True(vm.AucunType);
        Assert.True(vm.AucunePeriode);
        Assert.False(vm.AucunNiveau);
        Assert.False(vm.MatriceDisponible);
        Assert.Empty(vm.Colonnes);
    }

    [Fact]
    public async Task Un_echec_de_chargement_est_signale_sans_texte_technique_et_Reessayer_recharge()
    {
        var cadre = CadreFrais.AvecDonnees();
        cadre.Grilles.EchecLecture = new InvalidOperationException("SQLite Error 14: 'unable to open database file'");
        var vm = cadre.CreerTarifs();
        await vm.ChargerAsync();

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Les tarifs n'ont pas pu être chargés sur ce poste. Vos données sont conservées ; réessayez.", vm.ErreurChargement);
        Assert.DoesNotContain("SQLite", vm.ErreurChargement);

        cadre.Grilles.EchecLecture = null;
        await vm.ReessayerChargementCommand.ExecuteAsync(null);

        Assert.False(vm.ChargementEchoue);
        Assert.Equal(4, vm.Lignes.Count);
    }

    [Fact]
    public async Task Les_donnees_sont_relues_a_chaque_chargement_et_deux_chargements_simultanes_ne_dupliquent_rien()
    {
        var (cadre, vm) = await CreerAsync();

        await Task.WhenAll(vm.ChargerAsync(), vm.ChargerAsync(), vm.ChargerAsync());
        Assert.Equal(4, vm.Lignes.Count);

        cadre.AjouterNiveau("CM2", CycleApi.Primaire);
        await vm.ChargerAsync();

        Assert.Equal(5, vm.Lignes.Count);
        Assert.Contains(vm.Lignes, l => l.NiveauNom == "CM2");
    }

    // ---------- Secteur et type d'enseignement ----------

    [Fact]
    public async Task Le_choix_du_type_d_enseignement_n_apparait_que_si_les_deux_sont_actifs_et_change_la_matrice()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            c.TypesEnseignement.Preactiver(TypeEnseignementApi.General);
            c.TypesEnseignement.Preactiver(TypeEnseignementApi.Professionnel);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m, typeEnseignement: TypeEnseignementApi.General);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 75000m, typeEnseignement: TypeEnseignementApi.Professionnel);
        });

        Assert.True(vm.AfficherChoixTypeEnseignement);
        Assert.True(vm.VueGenerale);
        Assert.Equal(F(45000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
        Assert.False(vm.ADesAnciensTarifs);

        vm.AfficherVueProfessionnelleCommand.Execute(null);

        Assert.True(vm.VueProfessionnelle);
        Assert.False(vm.VueGenerale);
        Assert.Equal(F(75000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
        Assert.False(vm.ADesAnciensTarifs);

        vm.AfficherVueGeneraleCommand.Execute(null);

        Assert.Equal(F(45000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);

        // La vue choisie survit à un rechargement.
        vm.AfficherVueProfessionnelleCommand.Execute(null);
        await vm.ChargerAsync();
        Assert.True(vm.VueProfessionnelle);
        Assert.Equal(F(75000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
    }

    [Fact]
    public async Task Avec_un_seul_type_d_enseignement_actif_la_matrice_l_utilise_sans_rien_demander()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            c.TypesEnseignement.Preactiver(TypeEnseignementApi.Professionnel);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 75000m, typeEnseignement: TypeEnseignementApi.Professionnel);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Cp, 30000m, typeEnseignement: TypeEnseignementApi.General);
        });

        Assert.False(vm.AfficherChoixTypeEnseignement);
        Assert.Equal(F(75000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
        var ancien = Assert.Single(vm.AnciensTarifs);
        Assert.Contains("Type d'enseignement non activé", ancien.Raisons);
        Assert.False(ancien.PeutConvertir);
        Assert.Equal("Ce type d'enseignement n'est pas activé pour votre établissement.", ancien.MotifConversionImpossible);
    }

    // ---------- Anciens tarifs ----------

    [Fact]
    public async Task Un_tarif_sans_niveau_ou_d_un_autre_secteur_est_un_ancien_tarif_avec_son_motif_et_n_entre_pas_dans_la_matrice()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, null, 45000m);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 99000m, secteur: SecteurApi.Public);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Cinquieme, 41000m);
        });

        Assert.True(vm.ADesAnciensTarifs);
        Assert.Equal("2 anciens tarifs à vérifier", vm.AnciensTarifsTitre);
        var sansNiveau = vm.AnciensTarifs.Single(a => a.Grille.NiveauClasseId is null);
        Assert.Equal(["Sans niveau de classe"], sansNiveau.Raisons);
        Assert.Equal("Scolarité — Annuel", sansNiveau.Titre);
        Assert.Equal($"{F(45000m)} · Tous les niveaux · Secteur privé · Général", sansNiveau.Detail);
        Assert.True(sansNiveau.PeutConvertir);
        var autreSecteur = vm.AnciensTarifs.Single(a => a.Grille.NiveauClasseNom == "6ème");
        Assert.Equal(["Secteur différent de votre établissement : ne s'applique à aucune classe"], autreSecteur.Raisons);
        // Le tarif du mauvais secteur ne s'affiche pas comme s'il était valable ; le bon, oui.
        Assert.False(Cellule(vm, "6ème", "Scolarité").ADesTarif);
        Assert.Equal(F(41000m), Cellule(vm, "5ème", "Scolarité").MontantTexte);
    }

    [Fact]
    public async Task Un_tarif_dont_le_type_est_archive_est_signale_et_ne_se_convertit_pas()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            var transport = c.Types.Ajouter("Transport", archive: true);
            c.Grilles.Ajouter(transport, c.Annuel, c.Sixieme, 10000m);
        });

        var ancien = Assert.Single(vm.AnciensTarifs);

        Assert.Equal(["Type de frais archivé"], ancien.Raisons);
        Assert.False(ancien.PeutConvertir);
        Assert.False(ancien.ConvertirCommand.CanExecute(null));
        Assert.Equal("Son type de frais est archivé : restaurez-le d'abord, ou retirez ce tarif.", ancien.MotifConversionImpossible);
        Assert.True(ancien.RetirerCommand.CanExecute(null));
    }

    [Fact]
    public async Task Convertir_un_tarif_sans_niveau_cree_un_tarif_par_niveau_garde_ceux_qui_existent_puis_retire_l_ancien()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, null, 45000m);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 50000m);
        });
        cadre.Modale.ReponseConfirmation = true;
        var ancien = vm.AnciensTarifs.Single();
        var idAncien = ancien.Grille.Id;

        await ((IAsyncRelayCommand)ancien.ConvertirCommand).ExecuteAsync(null);

        var confirmation = Assert.Single(cadre.Modale.Confirmations);
        Assert.Equal("Convertir ce tarif ?", confirmation.Titre);
        Assert.Equal(
            $"« Scolarité — Annuel » : {F(45000m)} sera enregistré pour 3 niveaux (1 niveau déjà renseigné ne sera pas modifié), pour votre établissement. L'ancien tarif sera ensuite retiré.",
            confirmation.Message);
        Assert.Equal(["CP", "5ème", "Seconde"], cadre.Grilles.Creations.Select(r => cadre.Niveaux.Niveaux.Single(n => n.Id == r.NiveauClasseId).Nom));
        Assert.All(cadre.Grilles.Creations, r => Assert.Equal(45000m, r.Montant));
        Assert.Equal([idAncien], cadre.Grilles.Archivees);
        Assert.Empty(vm.AnciensTarifs);
        Assert.Equal(F(50000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
        Assert.Equal(F(45000m), Cellule(vm, "CP", "Scolarité").MontantTexte);
        Assert.Equal($"« Scolarité — Annuel » : {F(45000m)} appliqué à 3 niveaux (1 déjà renseigné conservé). L'ancien tarif est retiré.", vm.MessageSucces);
    }

    [Fact]
    public async Task Convertir_un_tarif_d_un_autre_secteur_le_recree_pour_le_secteur_de_l_etablissement()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m, secteur: SecteurApi.Public));
        cadre.Modale.ReponseConfirmation = true;

        await ((IAsyncRelayCommand)vm.AnciensTarifs.Single().ConvertirCommand).ExecuteAsync(null);

        var creation = Assert.Single(cadre.Grilles.Creations);
        Assert.Equal(SecteurApi.Prive, creation.Secteur);
        Assert.Equal(cadre.Sixieme.Id, creation.NiveauClasseId);
        Assert.Single(cadre.Grilles.Archivees);
        Assert.Empty(vm.AnciensTarifs);
        Assert.Equal(F(45000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
    }

    [Fact]
    public async Task Refuser_la_conversion_ne_change_rien()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, null, 45000m));
        cadre.Modale.ReponseConfirmation = false;

        await ((IAsyncRelayCommand)vm.AnciensTarifs.Single().ConvertirCommand).ExecuteAsync(null);

        Assert.Empty(cadre.Grilles.Creations);
        Assert.Empty(cadre.Grilles.Archivees);
        Assert.Single(vm.AnciensTarifs);
        Assert.Null(vm.MessageSucces);
    }

    [Fact]
    public async Task Retirer_un_ancien_tarif_demande_confirmation_puis_le_retire()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, null, 45000m));
        cadre.Modale.ReponseConfirmation = true;
        var ancien = vm.AnciensTarifs.Single();

        await ((IAsyncRelayCommand)ancien.RetirerCommand).ExecuteAsync(null);

        var confirmation = Assert.Single(cadre.Modale.Confirmations);
        Assert.Equal("Retirer ce tarif ?", confirmation.Titre);
        Assert.Equal($"« Scolarité — Annuel » ({ancien.Detail}) sera retiré. Les frais déjà assignés aux élèves ne changent pas.", confirmation.Message);
        Assert.True(confirmation.Destructif);
        Assert.Empty(vm.AnciensTarifs);
        Assert.Equal($"Le tarif « Scolarité — Annuel » ({F(45000m)}) est retiré.", vm.MessageSucces);
    }

    // ---------- Édition d'une case ----------

    [Fact]
    public async Task Definir_un_montant_cree_le_tarif_avec_le_secteur_de_l_etablissement_et_annonce_le_resultat()
    {
        var (cadre, vm) = await CreerAsync(c => c.DefinirSecteur(SecteurApi.Public));

        var cellule = await Saisir(vm, "CP", "Scolarité", "45 000");

        var creation = Assert.Single(cadre.Grilles.Creations);
        Assert.Equal(cadre.Scolarite.Id, creation.TypeFraisId);
        Assert.Equal(cadre.Annuel.Id, creation.PeriodeFraisId);
        Assert.Equal(cadre.Cp.Id, creation.NiveauClasseId);
        Assert.Equal(SecteurApi.Public, creation.Secteur);
        Assert.Equal(TypeEnseignementApi.General, creation.TypeEnseignement);
        Assert.Equal(45000m, creation.Montant);
        Assert.Equal($"Tarif de CP enregistré : {F(45000m)} (« Scolarité », Annuel). Les élèves déjà inscrits dans ce niveau sont facturés si le frais est obligatoire.", vm.MessageSucces);
        Assert.Null(vm.MessageErreur);
        Assert.Equal(F(45000m), Cellule(vm, "CP", "Scolarité").MontantTexte);
        Assert.False(cellule.EstEnCours);
    }

    [Fact]
    public async Task Modifier_un_montant_annonce_l_ancien_et_le_nouveau_et_precise_que_les_frais_assignes_ne_changent_pas()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        var grille = cadre.Grilles.Grilles.Single();

        await Saisir(vm, "6ème", "Scolarité", "50000");

        Assert.Equal((grille.Id, 50000m), Assert.Single(cadre.Grilles.Modifications));
        Assert.Empty(cadre.Grilles.Creations);
        Assert.Equal($"Tarif de 6ème modifié : {F(45000m)} → {F(50000m)} (« Scolarité », Annuel). Il s'applique aux nouveaux frais ; les frais déjà payés ne changent jamais.", vm.MessageSucces);
        Assert.Equal(F(50000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
    }

    [Fact]
    public async Task Ouvrir_la_saisie_prerempli_le_montant_actuel_et_laisse_une_case_vide_vide()
    {
        var (_, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        var remplie = Cellule(vm, "6ème", "Scolarité");
        var vide = Cellule(vm, "CP", "Scolarité");

        remplie.CommencerCommand.Execute(null);
        vide.CommencerCommand.Execute(null);

        Assert.False(remplie.EstEnEdition);
        Assert.True(vide.EstEnEdition);
        Assert.Equal(string.Empty, vide.Brouillon);

        remplie.CommencerCommand.Execute(null);

        Assert.True(remplie.EstEnEdition);
        Assert.False(vide.EstEnEdition);
        Assert.Equal("45000", remplie.Brouillon);

        remplie.AnnulerCommand.Execute(null);

        Assert.False(remplie.EstEnEdition);
    }

    [Theory]
    [InlineData("45.000", "Saisissez le montant en chiffres, sans point ni virgule (ex. 45000 ou 45 000).")]
    [InlineData("45,5", "Saisissez le montant en chiffres, sans point ni virgule (ex. 45000 ou 45 000).")]
    [InlineData("abc", "Saisissez le montant en chiffres, sans point ni virgule (ex. 45000 ou 45 000).")]
    [InlineData("", "Saisissez le montant en chiffres, sans point ni virgule (ex. 45000 ou 45 000).")]
    [InlineData("0", "Le montant doit être supérieur à 0 FCFA.")]
    public async Task Une_saisie_ambigue_ou_invalide_est_refusee_dans_la_case_sans_appeler_le_service(string texte, string attendu)
    {
        var (cadre, vm) = await CreerAsync();

        var cellule = await Saisir(vm, "CP", "Scolarité", texte);

        Assert.Equal(attendu, cellule.Erreur);
        Assert.True(cellule.EstEnEdition);
        Assert.Empty(cadre.Grilles.Creations);
        Assert.Empty(cadre.Grilles.Modifications);
    }

    [Fact]
    public async Task Un_montant_au_dela_du_plafond_est_refuse_dans_la_case()
    {
        var (cadre, vm) = await CreerAsync();

        var cellule = await Saisir(vm, "CP", "Scolarité", "10 000 001");

        Assert.Equal($"Le montant ne peut pas dépasser {F(ReglesTarif.MontantMaximum)}. Vérifiez le nombre de zéros.", cellule.Erreur);
        Assert.Empty(cadre.Grilles.Creations);
    }

    [Fact]
    public async Task Un_montant_inchange_ferme_la_saisie_sans_rien_ecrire_ni_annoncer()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));

        var cellule = await Saisir(vm, "6ème", "Scolarité", "45 000");

        Assert.False(cellule.EstEnEdition);
        Assert.Empty(cadre.Grilles.Modifications);
        Assert.Null(vm.MessageSucces);
        Assert.Null(vm.MessageErreur);
    }

    [Fact]
    public async Task Un_montant_eleve_est_enregistre_avec_un_avertissement_qui_apparait_deja_pendant_la_saisie()
    {
        var (cadre, vm) = await CreerAsync();
        var cellule = Cellule(vm, "CP", "Scolarité");
        cellule.CommencerCommand.Execute(null);

        cellule.Brouillon = "3 000 000";
        Assert.Equal($"Ce montant est élevé ({F(3000000m)}) : vérifiez qu'il n'y a pas un zéro de trop.", cellule.Avertissement);
        cellule.Brouillon = "1000";
        Assert.Null(cellule.Avertissement);
        cellule.Brouillon = "n'importe quoi";
        Assert.Null(cellule.Avertissement);

        cellule.Brouillon = "3 000 000";
        await Valider(cellule);

        Assert.Equal(3000000m, Assert.Single(cadre.Grilles.Creations).Montant);
        Assert.EndsWith($"Ce montant est élevé ({F(3000000m)}) : vérifiez qu'il n'y a pas un zéro de trop.", vm.MessageSucces);
    }

    [Fact]
    public async Task Un_refus_du_service_laisse_la_case_ouverte_avec_le_motif_et_la_saisie_intacte()
    {
        var (cadre, vm) = await CreerAsync();
        cadre.Grilles.EchecEcriture = new DomainException("Un tarif existe déjà pour CP, « Scolarité » et « Annuel ». Modifiez son montant au lieu d'en créer un second.");

        var cellule = await Saisir(vm, "CP", "Scolarité", "45000");

        Assert.True(cellule.EstEnEdition);
        Assert.Equal("45000", cellule.Brouillon);
        Assert.Equal("Un tarif existe déjà pour CP, « Scolarité » et « Annuel ». Modifiez son montant au lieu d'en créer un second.", cellule.Erreur);
        Assert.Equal(cellule.Erreur, vm.MessageErreur);
        Assert.Null(vm.MessageSucces);
        Assert.False(cellule.EstEnCours);
    }

    [Fact]
    public async Task Une_erreur_technique_n_est_jamais_affichee_et_chaque_option_a_son_propre_message()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        cadre.Grilles.EchecEcriture = new InvalidOperationException("SQLite Error 5: 'database is locked'");

        var creation = await Saisir(vm, "CP", "Scolarité", "30000");
        Assert.Equal("Le tarif n'a pas pu être enregistré sur ce poste. Vos données sont conservées ; réessayez.", creation.Erreur);

        var modification = await Saisir(vm, "6ème", "Scolarité", "50000");
        Assert.Equal("Le montant n'a pas pu être modifié sur ce poste. Rien n'a été changé ; réessayez.", modification.Erreur);

        Assert.DoesNotContain("SQLite", creation.Erreur);
        Assert.DoesNotContain("SQLite", modification.Erreur);
        Assert.DoesNotContain("SQLite", vm.MessageErreur);
    }

    // ---------- Retirer un tarif ----------

    [Fact]
    public async Task Retirer_un_tarif_demande_confirmation_en_nommant_le_niveau_le_type_la_periode_et_le_montant()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        cadre.Modale.ReponseConfirmation = true;
        var cellule = Cellule(vm, "6ème", "Scolarité");
        var id = cadre.Grilles.Grilles.Single().Id;

        await ((IAsyncRelayCommand)cellule.RetirerCommand).ExecuteAsync(null);

        var confirmation = Assert.Single(cadre.Modale.Confirmations);
        Assert.Equal("Retirer ce tarif ?", confirmation.Titre);
        Assert.Equal(
            $"Tarif de 6ème pour « Scolarité » (Annuel) : {F(45000m)}. Aucun élève n'a encore ce frais. Les prochains élèves de ce niveau ne seront plus facturés.",
            confirmation.Message);
        Assert.Equal("Retirer", confirmation.TexteConfirmer);
        Assert.True(confirmation.Destructif);
        Assert.Equal([id], cadre.Grilles.Archivees);
        Assert.Equal("Le tarif de 6ème pour « Scolarité » (Annuel) est retiré. Aucun élève n'a encore ce frais.", vm.MessageSucces);
        Assert.False(Cellule(vm, "6ème", "Scolarité").ADesTarif);
    }

    [Fact]
    public async Task Refuser_la_confirmation_garde_le_tarif()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        cadre.Modale.ReponseConfirmation = false;

        await ((IAsyncRelayCommand)Cellule(vm, "6ème", "Scolarité").RetirerCommand).ExecuteAsync(null);

        Assert.Empty(cadre.Grilles.Archivees);
        Assert.True(Cellule(vm, "6ème", "Scolarité").ADesTarif);
        Assert.Null(vm.MessageSucces);
    }

    // ---------- Saisie en lot et copie ----------

    [Fact]
    public async Task Appliquer_a_tous_cree_un_tarif_par_niveau_sans_tarif_et_conserve_les_autres()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        string? resume = null;
        cadre.Modale.Script = modale =>
        {
            var m = Assert.IsType<AppliquerMontantNiveauxViewModel>(modale);
            resume = m.Resume;
            m.Montant = "40 000";
            m.AppliquerCommand.Execute(null);
            return Task.CompletedTask;
        };

        await ((IAsyncRelayCommand)vm.Colonnes.Single(c => c.Nom == "Scolarité").AppliquerATousCommand).ExecuteAsync(null);

        Assert.Equal("Le montant sera enregistré pour 3 niveaux sans tarif : « Scolarité » — Annuel. Le niveau déjà renseigné ne sera pas modifié.", resume);
        Assert.Equal(["CP", "5ème", "Seconde"], cadre.Grilles.Creations.Select(r => cadre.Niveaux.Niveaux.Single(n => n.Id == r.NiveauClasseId).Nom));
        Assert.All(cadre.Grilles.Creations, r => Assert.Equal(40000m, r.Montant));
        Assert.Equal(F(45000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
        Assert.Equal($"{F(40000m)} appliqués à 3 niveaux pour « Scolarité » (Annuel) ; 1 niveau déjà renseigné conservé.", vm.MessageSucces);
    }

    [Fact]
    public async Task Annuler_la_saisie_en_lot_n_ecrit_rien()
    {
        var (cadre, vm) = await CreerAsync();

        await ((IAsyncRelayCommand)vm.Colonnes[0].AppliquerATousCommand).ExecuteAsync(null);

        Assert.Equal(1, cadre.Modale.NombreOuvertures);
        Assert.Empty(cadre.Grilles.Creations);
        Assert.Null(vm.MessageSucces);
        Assert.Null(vm.MessageErreur);
    }

    [Fact]
    public async Task Le_montant_de_la_saisie_en_lot_est_controle_dans_la_modale()
    {
        var (cadre, vm) = await CreerAsync();
        string? erreur = null;
        string? avertissement = null;
        cadre.Modale.Script = modale =>
        {
            var m = (AppliquerMontantNiveauxViewModel)modale;
            m.Montant = "45.000";
            m.AppliquerCommand.Execute(null);
            erreur = m.MontantErreur;
            m.Montant = "5 000 000";
            avertissement = m.MontantAvertissement;
            return Task.CompletedTask;
        };

        await ((IAsyncRelayCommand)vm.Colonnes[0].AppliquerATousCommand).ExecuteAsync(null);

        Assert.Equal("Saisissez le montant en chiffres, sans point ni virgule (ex. 45000 ou 45 000).", erreur);
        Assert.Equal($"Ce montant est élevé ({F(5000000m)}) : vérifiez qu'il n'y a pas un zéro de trop.", avertissement);
        Assert.Empty(cadre.Grilles.Creations);
    }

    [Fact]
    public async Task Appliquer_a_tous_le_dit_quand_tous_les_niveaux_ont_deja_un_tarif()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            foreach (var niveau in new[] { c.Cp, c.Cinquieme, c.Sixieme, c.Seconde })
            {
                c.Grilles.Ajouter(c.Scolarite, c.Annuel, niveau, 40000m);
            }
        });

        await ((IAsyncRelayCommand)vm.Colonnes.Single(c => c.Nom == "Scolarité").AppliquerATousCommand).ExecuteAsync(null);

        Assert.Equal("Tous les niveaux ont déjà un tarif pour « Scolarité » (Annuel). Modifiez-les un par un si besoin.", vm.MessageErreur);
        Assert.Equal(0, cadre.Modale.NombreOuvertures);
    }

    [Fact]
    public async Task Une_saisie_en_lot_qui_echoue_s_arrete_et_dit_combien_de_tarifs_ont_ete_enregistres()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.EchecAPartirDe = 2);
        cadre.Modale.Script = modale =>
        {
            var m = (AppliquerMontantNiveauxViewModel)modale;
            m.Montant = "40000";
            m.AppliquerCommand.Execute(null);
            return Task.CompletedTask;
        };

        await ((IAsyncRelayCommand)vm.Colonnes.Single(c => c.Nom == "Scolarité").AppliquerATousCommand).ExecuteAsync(null);

        Assert.Equal(2, cadre.Grilles.Creations.Count);
        Assert.Equal(
            "2 tarifs ont été enregistrés avant l'arrêt de l'opération. Vous n'avez pas le droit d'ajouter un tarif. Demandez à un administrateur de le faire.",
            vm.MessageErreur);
        Assert.Null(vm.MessageSucces);
        Assert.Equal(F(40000m), Cellule(vm, "CP", "Scolarité").MontantTexte);
        Assert.False(Cellule(vm, "6ème", "Scolarité").ADesTarif);
    }

    [Fact]
    public async Task Copier_depuis_un_niveau_ne_copie_que_ce_que_la_cible_n_a_pas()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m);
            c.Grilles.Ajouter(c.Inscription, c.Annuel, c.Sixieme, 20000m);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Cinquieme, 30000m);
        });
        string[]? sources = null;
        cadre.Modale.Script = modale =>
        {
            var m = Assert.IsType<CopierTarifsNiveauViewModel>(modale);
            sources = m.Sources.Select(s => s.Libelle).ToArray();
            m.SourceSelectionnee = m.Sources.Single(s => s.Nom == "6ème");
            m.CopierCommand.Execute(null);
            return Task.CompletedTask;
        };

        await ((IAsyncRelayCommand)vm.Lignes.Single(l => l.NiveauNom == "5ème").CopierCommand).ExecuteAsync(null);

        Assert.Equal(["6ème (2 tarifs)"], sources);
        var creation = Assert.Single(cadre.Grilles.Creations);
        Assert.Equal(cadre.Inscription.Id, creation.TypeFraisId);
        Assert.Equal(cadre.Cinquieme.Id, creation.NiveauClasseId);
        Assert.Equal(20000m, creation.Montant);
        Assert.Equal(F(30000m), Cellule(vm, "5ème", "Scolarité").MontantTexte);
        Assert.Equal("1 tarif copié de 6ème vers 5ème pour « Annuel ».", vm.MessageSucces);
    }

    [Fact]
    public async Task Copier_est_refuse_quand_aucun_autre_niveau_n_a_de_tarif()
    {
        var (cadre, vm) = await CreerAsync();

        await ((IAsyncRelayCommand)vm.Lignes[0].CopierCommand).ExecuteAsync(null);

        Assert.Equal("Aucun autre niveau n'a encore de tarif pour « Annuel » : il n'y a rien à copier.", vm.MessageErreur);
        Assert.Equal(0, cadre.Modale.NombreOuvertures);
    }

    [Fact]
    public async Task Copier_dit_quand_la_cible_a_deja_tous_les_tarifs_de_la_source()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Cinquieme, 30000m);
        });
        cadre.Modale.Script = modale =>
        {
            var m = (CopierTarifsNiveauViewModel)modale;
            m.SourceSelectionnee = m.Sources.Single(s => s.Nom == "6ème");
            m.CopierCommand.Execute(null);
            return Task.CompletedTask;
        };

        await ((IAsyncRelayCommand)vm.Lignes.Single(l => l.NiveauNom == "5ème").CopierCommand).ExecuteAsync(null);

        Assert.Equal("5ème a déjà un tarif pour chacun des types de 6ème. Rien n'a été copié.", vm.MessageErreur);
        Assert.Empty(cadre.Grilles.Creations);
    }

    [Fact]
    public async Task La_modale_de_copie_exige_le_choix_d_un_niveau()
    {
        var (cadre, vm) = await CreerAsync(c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        string? erreur = null;
        cadre.Modale.Script = modale =>
        {
            var m = (CopierTarifsNiveauViewModel)modale;
            m.CopierCommand.Execute(null);
            erreur = m.SourceErreur;
            return Task.CompletedTask;
        };

        await ((IAsyncRelayCommand)vm.Lignes.Single(l => l.NiveauNom == "5ème").CopierCommand).ExecuteAsync(null);

        Assert.Equal("Choisissez le niveau dont vous voulez copier les tarifs.", erreur);
        Assert.Empty(cadre.Grilles.Creations);
    }

    // ---------- Droits ----------

    [Fact]
    public async Task Sans_les_droits_la_matrice_se_consulte_mais_rien_ne_s_ouvre_ni_ne_s_applique()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            OuvrirSession("autre.module");
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, null, 41000m);
        });

        Assert.True(vm.EstEnLectureSeule);
        Assert.Equal(F(45000m), Cellule(vm, "6ème", "Scolarité").MontantTexte);
        Assert.All(vm.Lignes.SelectMany(l => l.Cellules), c =>
        {
            Assert.False(c.CommencerCommand.CanExecute(null));
            Assert.False(c.RetirerCommand.CanExecute(null));
        });
        Assert.All(vm.Colonnes, c => Assert.False(c.AppliquerATousCommand.CanExecute(null)));
        Assert.All(vm.Lignes, l => Assert.False(l.CopierCommand.CanExecute(null)));
        var ancien = vm.AnciensTarifs.Single();
        Assert.False(ancien.ConvertirCommand.CanExecute(null));
        Assert.False(ancien.RetirerCommand.CanExecute(null));
        Assert.Empty(cadre.Grilles.Creations);
    }

    [Fact]
    public async Task Avec_le_seul_droit_de_modifier_une_case_remplie_s_ouvre_et_une_case_vide_non()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            OuvrirSession(CodesPermission.GrilleTarifaireModifier);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m);
        });

        Assert.False(vm.EstEnLectureSeule);
        Assert.True(Cellule(vm, "6ème", "Scolarité").CommencerCommand.CanExecute(null));
        Assert.False(Cellule(vm, "CP", "Scolarité").CommencerCommand.CanExecute(null));
        Assert.False(Cellule(vm, "6ème", "Scolarité").RetirerCommand.CanExecute(null));
    }

    [Fact]
    public async Task Avec_les_droits_de_l_administrateur_tout_est_permis()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            OuvrirSession(CodesPermission.GrilleTarifaireCreer, CodesPermission.GrilleTarifaireModifier, CodesPermission.GrilleTarifaireArchiver);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m);
        });

        Assert.False(vm.EstEnLectureSeule);
        Assert.True(Cellule(vm, "CP", "Scolarité").CommencerCommand.CanExecute(null));
        Assert.True(Cellule(vm, "6ème", "Scolarité").RetirerCommand.CanExecute(null));
        Assert.True(vm.Colonnes[0].AppliquerATousCommand.CanExecute(null));
        Assert.True(vm.Lignes[0].CopierCommand.CanExecute(null));
    }

    // ---------- Type payé une seule fois par an ----------

    private static void RendreAnnuel(CadreFrais c) =>
        c.Types.Types[c.Types.Types.FindIndex(t => t.Id == c.Inscription.Id)] = c.Inscription with { Recurrent = false };

    [Fact]
    public async Task Un_type_annuel_n_a_de_colonne_que_dans_la_periode_annuelle()
    {
        var (_, vm) = await CreerAsync(RendreAnnuel);

        Assert.Equal(["Inscription", "Scolarité"], vm.Colonnes.Select(c => c.Nom));

        vm.Periodes[1].SelectionnerCommand.Execute(null);

        Assert.Equal("Trimestre 1", vm.PeriodeNom);
        Assert.Equal(["Scolarité"], vm.Colonnes.Select(c => c.Nom));
        Assert.All(vm.Lignes, l => Assert.Equal(["Scolarité"], l.Cellules.Select(c => c.TypeNom)));
        Assert.Contains("4 cases sans tarif sur 4", vm.CouvertureTexte);
    }

    [Fact]
    public async Task Le_tarif_d_un_type_annuel_saisi_sur_un_trimestre_reste_dans_les_anciens_tarifs()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            RendreAnnuel(c);
            c.Grilles.Ajouter(c.Inscription, c.Trimestre1, c.Cp, 10000m);
        });

        var ancien = Assert.Single(vm.AnciensTarifs);
        Assert.Equal("Inscription — Trimestre 1", ancien.Titre);
        Assert.Contains("Annuel", ancien.MotifConversionImpossible);
        Assert.Single(cadre.Grilles.Grilles);
        Assert.Empty(cadre.Grilles.Archivees);
    }

    [Fact]
    public async Task Sans_periode_annuelle_un_type_annuel_va_dans_la_premiere_periode()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            RendreAnnuel(c);
            c.Periodes.Periodes.RemoveAll(p => p.Id == c.Annuel.Id);
            c.Periodes.Ajouter("Trimestre 2");
        });

        Assert.Equal("Trimestre 1", vm.PeriodeNom);
        Assert.Equal(["Inscription", "Scolarité"], vm.Colonnes.Select(c => c.Nom));

        vm.Periodes[1].SelectionnerCommand.Execute(null);

        Assert.Equal(["Scolarité"], vm.Colonnes.Select(c => c.Nom));
    }
}
