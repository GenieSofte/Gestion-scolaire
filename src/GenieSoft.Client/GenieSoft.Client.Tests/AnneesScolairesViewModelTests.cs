using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Section « Années scolaires » de Paramètres &gt; Académique (RAPPORT.md §96, Phase 1) : règles de validation affichées sous les
/// champs, dates enregistrées comme des jours de calendrier, messages de succès et d'échec propres à chaque action, refus d'archivage
/// chiffré, génération des périodes et droits.</summary>
[Collection("État applicatif statique séquentiel")]
public class AnneesScolairesViewModelTests : IDisposable
{
    public AnneesScolairesViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly DateTime Debut2026 = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fin2027 = new(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    private static DateTimeOffset Jour(int annee, int mois, int jour, int decalageHeures = 0) =>
        new(annee, mois, jour, 0, 0, 0, TimeSpan.FromHours(decalageHeures));

    private sealed record Contexte(AnneesScolairesViewModel Vm, FauxAnnees Annees, FauxPeriodes Periodes, FauxDependants Dependants, FauxServiceModal Modal);

    private static async Task<Contexte> CreerAsync(Action<FauxAnnees, FauxPeriodes>? preparer = null)
    {
        var annees = new FauxAnnees();
        var periodes = new FauxPeriodes();
        preparer?.Invoke(annees, periodes);
        var dependants = new FauxDependants();
        var modal = new FauxServiceModal();
        var vm = new AnneesScolairesViewModel(annees, periodes, dependants, modal);
        await vm.ChargerAsync();
        return new Contexte(vm, annees, periodes, dependants, modal);
    }

    private static AnneeScolaireApiDto Annee(string libelle, DateTime debut, DateTime fin) => new(Guid.NewGuid(), libelle, debut, fin);

    // ---------- Chargement ----------

    [Fact]
    public async Task Les_annees_se_listent_de_la_plus_recente_a_la_plus_ancienne_et_l_annee_en_cours_est_selectionnee()
    {
        var aujourdhui = DateTime.Today;
        var courante = Annee("Courante", aujourdhui.AddMonths(-3), aujourdhui.AddMonths(6));
        var passee = Annee("Passée", aujourdhui.AddYears(-1).AddMonths(-3), aujourdhui.AddYears(-1).AddMonths(6));
        var c = await CreerAsync((a, _) => { a.Annees.Add(passee); a.Annees.Add(courante); });

        Assert.Equal(["Courante", "Passée"], c.Vm.Annees.Select(a => a.Libelle));
        Assert.Equal("Courante", c.Vm.AnneeSelectionnee?.Libelle);
        Assert.True(c.Vm.Annees[0].EstEnCours);
        Assert.False(c.Vm.Annees[1].EstEnCours);
        Assert.True(c.Vm.Annees[0].EstSelectionnee);
    }

    [Fact]
    public async Task Les_periodes_affichees_sont_celles_de_l_annee_selectionnee_dans_l_ordre_chronologique()
    {
        var annee = Annee("2026-2027", Debut2026, Fin2027);
        var autre = Annee("2025-2026", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc));
        var c = await CreerAsync((a, p) =>
        {
            a.Annees.Add(annee);
            a.Annees.Add(autre);
            p.Periodes.Add(new PeriodeNotationApiDto(Guid.NewGuid(), annee.Id, "Trimestre 2", new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 3, 31, 0, 0, 0, DateTimeKind.Utc), false, false));
            p.Periodes.Add(new PeriodeNotationApiDto(Guid.NewGuid(), annee.Id, "Trimestre 1", Debut2026, new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc), false, false));
            p.Periodes.Add(new PeriodeNotationApiDto(Guid.NewGuid(), autre.Id, "Ancienne", autre.DateDebut, autre.DateFin, false, false));
        });

        c.Vm.SelectionnerAnneeCommand.Execute(c.Vm.Annees.First(a => a.Libelle == "2026-2027"));

        Assert.Equal(["Trimestre 1", "Trimestre 2"], c.Vm.Periodes.Select(p => p.Nom));
        Assert.Equal("Périodes pédagogiques de 2026-2027", c.Vm.TitrePeriodes);
        Assert.False(c.Vm.AucunePeriode);
    }

    [Fact]
    public async Task Un_echec_de_chargement_verrouille_les_formulaires_et_Reessayer_les_rouvre()
    {
        var c = await CreerAsync((a, _) => a.EchecLecture = new InvalidOperationException("table introuvable"));

        Assert.True(c.Vm.ChargementEchoue);
        Assert.Equal("Les années scolaires n'ont pas pu être chargées sur ce poste.", c.Vm.ErreurChargement);
        Assert.DoesNotContain("table introuvable", c.Vm.ErreurChargement);
        Assert.False(c.Vm.PeutAjouterAnnee);
        Assert.False(c.Vm.AjoutAnneeActif);

        c.Vm.NouvelleAnneeDebut = Jour(2026, 9, 1);
        c.Vm.NouvelleAnneeFin = Jour(2027, 6, 30);
        await c.Vm.AjouterAnneeScolaireCommand.ExecuteAsync(null);
        Assert.Empty(c.Annees.Annees);

        c.Annees.EchecLecture = null;
        await c.Vm.ReessayerChargementCommand.ExecuteAsync(null);

        Assert.False(c.Vm.ChargementEchoue);
        Assert.True(c.Vm.PeutAjouterAnnee);
    }

    // ---------- Création d'une année ----------

    [Fact]
    public async Task Le_libelle_se_propose_d_apres_les_dates_tant_que_l_utilisateur_n_a_pas_tape_le_sien()
    {
        var c = await CreerAsync();

        c.Vm.NouvelleAnneeDebut = Jour(2027, 9, 1);
        c.Vm.NouvelleAnneeFin = Jour(2028, 6, 30);

        Assert.Equal("2027-2028", c.Vm.NouvelleAnneeLibelle);

        c.Vm.NouvelleAnneeLibelle = "Année Nord";
        c.Vm.NouvelleAnneeFin = Jour(2028, 7, 15);

        Assert.Equal("Année Nord", c.Vm.NouvelleAnneeLibelle);
    }

    [Fact]
    public async Task Les_erreurs_n_apparaissent_que_sur_les_champs_deja_touches()
    {
        var c = await CreerAsync();

        c.Vm.NouvelleAnneeLibelle = "   ";

        Assert.Equal("Le libellé est obligatoire (ex. « 2027-2028 »).", c.Vm.NouvelleAnneeLibelleErreur);
        Assert.Null(c.Vm.NouvelleAnneeDebutErreur);
        Assert.Null(c.Vm.NouvelleAnneeFinErreur);
    }

    [Fact]
    public async Task Une_annee_est_creee_avec_des_dates_de_calendrier_meme_depuis_un_poste_a_l_est_de_Greenwich()
    {
        var c = await CreerAsync();

        // Le sélecteur renvoie un instant local : 01/09 à minuit en UTC+1 vaut le 31/08 à 23:00 en UTC.
        c.Vm.NouvelleAnneeDebut = Jour(2027, 9, 1, decalageHeures: 1);
        c.Vm.NouvelleAnneeFin = Jour(2028, 6, 30, decalageHeures: 1);
        c.Vm.NouvelleAnneeLibelle = "  2027-2028  ";
        await c.Vm.AjouterAnneeScolaireCommand.ExecuteAsync(null);

        var creee = Assert.Single(c.Annees.Annees);
        Assert.Equal("2027-2028", creee.Libelle);
        Assert.Equal(new DateTime(2027, 9, 1, 0, 0, 0, DateTimeKind.Utc), creee.DateDebut);
        Assert.Equal(new DateTime(2028, 6, 30, 0, 0, 0, DateTimeKind.Utc), creee.DateFin);
        Assert.Equal("L'année scolaire 2027-2028 est créée. Ajoutez maintenant ses périodes de notation.", c.Vm.MessageSucces);
        Assert.Null(c.Vm.MessageErreur);
        Assert.Equal("2027-2028", c.Vm.AnneeSelectionnee?.Libelle);
        // Le formulaire se vide puis propose aussitôt l'année d'après.
        Assert.Equal("2028-2029", c.Vm.NouvelleAnneeLibelle);
        Assert.Equal(Jour(2028, 9, 1), c.Vm.NouvelleAnneeDebut);
    }

    [Fact]
    public async Task Le_formulaire_propose_l_annee_qui_suit_la_plus_recente_sans_afficher_d_erreur()
    {
        var c = await CreerAsync((a, _) =>
        {
            a.Annees.Add(Annee("2025-2026", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc)));
            a.Annees.Add(Annee("2026-2027", Debut2026, Fin2027));
        });

        Assert.Equal("2027-2028", c.Vm.NouvelleAnneeLibelle);
        Assert.Equal(Jour(2027, 9, 1), c.Vm.NouvelleAnneeDebut);
        Assert.Equal(Jour(2028, 6, 30), c.Vm.NouvelleAnneeFin);
        Assert.Null(c.Vm.NouvelleAnneeLibelleErreur);
        Assert.Null(c.Vm.MessageErreur);

        c.Vm.NouvelleAnneeFin = Jour(2028, 7, 15); // le libellé proposé suit encore les dates
        Assert.Equal("2027-2028", c.Vm.NouvelleAnneeLibelle);

        await c.Vm.AjouterAnneeScolaireCommand.ExecuteAsync(null);
        Assert.Contains(c.Annees.Annees, a => a.Libelle == "2027-2028");
    }

    [Fact]
    public async Task Sans_aucune_annee_le_formulaire_reste_vide()
    {
        var c = await CreerAsync();

        Assert.Equal(string.Empty, c.Vm.NouvelleAnneeLibelle);
        Assert.Null(c.Vm.NouvelleAnneeDebut);
    }

    [Fact]
    public async Task Apres_chargement_le_bouton_Creer_l_annee_previent_qu_il_redevient_cliquable()
    {
        var c = await CreerAsync();
        var notifiees = new List<string?>();
        c.Vm.PropertyChanged += (_, e) => notifiees.Add(e.PropertyName);

        await c.Vm.ChargerAsync();

        Assert.True(c.Vm.AjoutAnneeActif);
        Assert.Contains(nameof(c.Vm.AjoutAnneeActif), notifiees);
        Assert.Contains(nameof(c.Vm.AjoutPeriodeActif), notifiees);
    }

    [Fact]
    public async Task Une_annee_qui_chevauche_une_autre_est_refusee_sous_la_date_de_fin_sans_appeler_le_service()
    {
        var existante = Annee("2026-2027", Debut2026, Fin2027);
        var c = await CreerAsync((a, _) => a.Annees.Add(existante));

        c.Vm.NouvelleAnneeDebut = Jour(2027, 3, 1);
        c.Vm.NouvelleAnneeFin = Jour(2027, 12, 31);
        c.Vm.NouvelleAnneeLibelle = "2027";
        await c.Vm.AjouterAnneeScolaireCommand.ExecuteAsync(null);

        Assert.Contains("chevauchent celles de l'année 2026-2027", c.Vm.NouvelleAnneeFinErreur);
        Assert.Equal("Corrigez les champs signalés en rouge avant de créer l'année scolaire.", c.Vm.MessageErreur);
        Assert.Single(c.Annees.Annees);
    }

    [Fact]
    public async Task Un_libelle_deja_utilise_est_refuse_sans_tenir_compte_de_la_casse_ni_des_accents()
    {
        var c = await CreerAsync((a, _) => a.Annees.Add(Annee("Année 2026", Debut2026, Fin2027)));

        c.Vm.NouvelleAnneeDebut = Jour(2028, 9, 1);
        c.Vm.NouvelleAnneeFin = Jour(2029, 6, 30);
        c.Vm.NouvelleAnneeLibelle = "ANNEE 2026";

        Assert.Equal("Une année nommée Année 2026 existe déjà.", c.Vm.NouvelleAnneeLibelleErreur);
    }

    [Fact]
    public async Task Une_duree_inhabituelle_donne_un_avertissement_mais_n_empeche_pas_la_creation()
    {
        var c = await CreerAsync();

        c.Vm.NouvelleAnneeDebut = Jour(2027, 9, 1);
        c.Vm.NouvelleAnneeFin = Jour(2028, 1, 31); // 5 mois
        Assert.Contains("inhabituel", c.Vm.NouvelleAnneeAvertissement);
        Assert.Null(c.Vm.NouvelleAnneeFinErreur);

        await c.Vm.AjouterAnneeScolaireCommand.ExecuteAsync(null);

        Assert.Single(c.Annees.Annees);
    }

    [Fact]
    public async Task Un_echec_technique_de_creation_affiche_le_message_de_l_option_jamais_le_texte_de_l_exception()
    {
        var c = await CreerAsync((a, _) => a.EchecEcriture = new InvalidOperationException("SQLITE_BUSY: database is locked"));

        c.Vm.NouvelleAnneeDebut = Jour(2027, 9, 1);
        c.Vm.NouvelleAnneeFin = Jour(2028, 6, 30);
        await c.Vm.AjouterAnneeScolaireCommand.ExecuteAsync(null);

        Assert.Equal("L'année scolaire n'a pas pu être enregistrée sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.", c.Vm.MessageErreur);
        Assert.Null(c.Vm.MessageSucces);
        Assert.Equal("2027-2028", c.Vm.NouvelleAnneeLibelle); // la saisie est conservée pour réessayer
        Assert.False(c.Vm.EstEnCoursAjoutAnnee);
    }

    [Fact]
    public async Task Un_refus_metier_du_service_est_affiche_tel_quel()
    {
        var c = await CreerAsync((a, _) => a.EchecEcriture = new DomainException("Une année nommée 2027-2028 existe déjà."));

        c.Vm.NouvelleAnneeDebut = Jour(2027, 9, 1);
        c.Vm.NouvelleAnneeFin = Jour(2028, 6, 30);
        await c.Vm.AjouterAnneeScolaireCommand.ExecuteAsync(null);

        Assert.Equal("Une année nommée 2027-2028 existe déjà.", c.Vm.MessageErreur);
    }

    // ---------- Périodes ----------

    private static async Task<Contexte> CreerAvecAnneeAsync()
    {
        var annee = Annee("2026-2027", Debut2026, Fin2027);
        return await CreerAsync((a, _) => a.Annees.Add(annee));
    }

    [Fact]
    public async Task Une_periode_est_creee_dans_l_annee_selectionnee_avec_un_message_qui_la_nomme()
    {
        var c = await CreerAvecAnneeAsync();

        c.Vm.NouvellePeriodeNom = "Trimestre 1";
        c.Vm.NouvellePeriodeDebut = Jour(2026, 9, 1);
        c.Vm.NouvellePeriodeFin = Jour(2026, 11, 30);
        await c.Vm.AjouterPeriodeCommand.ExecuteAsync(null);

        var periode = Assert.Single(c.Periodes.Periodes);
        Assert.Equal(c.Vm.AnneeSelectionnee!.Id, periode.AnneeScolaireId);
        Assert.Equal("La période « Trimestre 1 » est enregistrée (01/09/2026 – 30/11/2026).", c.Vm.MessageSucces);
        Assert.Single(c.Vm.Periodes);
        Assert.Equal(string.Empty, c.Vm.NouvellePeriodeNom);
    }

    [Fact]
    public async Task Une_periode_hors_des_dates_de_l_annee_est_refusee()
    {
        var c = await CreerAvecAnneeAsync();

        c.Vm.NouvellePeriodeNom = "Trimestre 1";
        c.Vm.NouvellePeriodeDebut = Jour(2026, 8, 1);
        c.Vm.NouvellePeriodeFin = Jour(2026, 11, 30);
        await c.Vm.AjouterPeriodeCommand.ExecuteAsync(null);

        Assert.Contains("dépasse les dates de l'année 2026-2027", c.Vm.NouvellePeriodeDebutErreur);
        Assert.Empty(c.Periodes.Periodes);
    }

    [Fact]
    public async Task Une_periode_qui_chevauche_une_autre_est_refusee_avec_le_nom_de_l_autre()
    {
        var c = await CreerAvecAnneeAsync();
        c.Vm.NouvellePeriodeNom = "Trimestre 1";
        c.Vm.NouvellePeriodeDebut = Jour(2026, 9, 1);
        c.Vm.NouvellePeriodeFin = Jour(2026, 12, 20);
        await c.Vm.AjouterPeriodeCommand.ExecuteAsync(null);

        c.Vm.NouvellePeriodeNom = "Trimestre 2";
        c.Vm.NouvellePeriodeDebut = Jour(2026, 12, 1);
        c.Vm.NouvellePeriodeFin = Jour(2027, 3, 1);
        await c.Vm.AjouterPeriodeCommand.ExecuteAsync(null);

        Assert.Contains("chevauche « Trimestre 1 »", c.Vm.NouvellePeriodeFinErreur);
        Assert.Single(c.Periodes.Periodes);
    }

    [Fact]
    public async Task Une_annee_vide_propose_de_generer_trois_trimestres_sans_trou_ni_chevauchement()
    {
        var c = await CreerAvecAnneeAsync();
        Assert.True(c.Vm.AucunePeriode);
        Assert.True(c.Vm.PeutGenererPeriodes);

        await c.Vm.GenererPeriodesCommand.ExecuteAsync("trimestres");

        Assert.Equal(["Trimestre 1", "Trimestre 2", "Trimestre 3"], c.Vm.Periodes.Select(p => p.Nom));
        var periodes = c.Periodes.Periodes.OrderBy(p => p.DateDebut).ToList();
        Assert.Equal(Debut2026, periodes[0].DateDebut);
        Assert.Equal(Fin2027, periodes[2].DateFin);
        Assert.Equal(periodes[0].DateFin.AddDays(1), periodes[1].DateDebut);
        Assert.Equal(periodes[1].DateFin.AddDays(1), periodes[2].DateDebut);
        Assert.Equal("3 trimestres sont créés pour 2026-2027. Ajustez leurs dates si besoin.", c.Vm.MessageSucces);
        Assert.False(c.Vm.PeutGenererPeriodes);
    }

    [Fact]
    public async Task Generer_deux_semestres_cree_deux_periodes_qui_couvrent_toute_l_annee()
    {
        var c = await CreerAvecAnneeAsync();

        await c.Vm.GenererPeriodesCommand.ExecuteAsync("semestres");

        Assert.Equal(["Semestre 1", "Semestre 2"], c.Vm.Periodes.Select(p => p.Nom));
        var periodes = c.Periodes.Periodes.OrderBy(p => p.DateDebut).ToList();
        Assert.Equal(Debut2026, periodes[0].DateDebut);
        Assert.Equal(Fin2027, periodes[1].DateFin);
        Assert.Equal("2 semestres sont créés pour 2026-2027. Ajustez leurs dates si besoin.", c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Une_generation_interrompue_dit_combien_de_periodes_existent_et_recharge_la_liste()
    {
        var c = await CreerAvecAnneeAsync();
        c.Periodes.EchecEcriture = new InvalidOperationException("disque plein");
        c.Periodes.EchouerALaCreationNumero = 2;

        await c.Vm.GenererPeriodesCommand.ExecuteAsync("trimestres");

        Assert.Single(c.Vm.Periodes);
        Assert.StartsWith("1 période(s) sur 3 ont été créées, puis : ", c.Vm.MessageErreur);
        Assert.DoesNotContain("disque plein", c.Vm.MessageErreur);
    }

    // ---------- Archivage ----------

    [Fact]
    public async Task Archiver_une_annee_utilisee_est_refuse_chiffres_a_l_appui_et_sans_afficher_de_confirmation()
    {
        var c = await CreerAvecAnneeAsync();
        c.Dependants.Annee = new DependantsArchivage([new ElementDependant("classe", "classes", 12), new ElementDependant("inscription", "inscriptions", 340)]);

        await c.Vm.ArchiverAnneeCommand.ExecuteAsync(c.Vm.Annees[0]);

        Assert.Equal("2026-2027 contient 12 classes et 340 inscriptions : elle ne peut pas être archivée.", c.Vm.MessageErreur);
        Assert.Empty(c.Modal.Confirmations);
        Assert.Empty(c.Annees.Archivees);
    }

    [Fact]
    public async Task Archiver_une_annee_vide_demande_confirmation_puis_l_archive_avec_un_message_de_succes()
    {
        var annee = Annee("2026-2027", Debut2026, Fin2027);
        var c = await CreerAsync((a, p) =>
        {
            a.Annees.Add(annee);
            p.Periodes.Add(new PeriodeNotationApiDto(Guid.NewGuid(), annee.Id, "Trimestre 1", Debut2026, new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc), false, false));
        });
        c.Modal.ReponseConfirmation = true;

        await c.Vm.ArchiverAnneeCommand.ExecuteAsync(c.Vm.Annees[0]);

        var confirmation = Assert.Single(c.Modal.Confirmations);
        Assert.True(confirmation.Destructif);
        Assert.Equal("Archiver", confirmation.TexteConfirmer);
        Assert.Contains("ainsi que sa période de notation", confirmation.Message);
        Assert.Equal([annee.Id], c.Annees.Archivees);
        Assert.Equal("L'année scolaire 2026-2027 est archivée.", c.Vm.MessageSucces);
        Assert.Empty(c.Vm.Annees);
    }

    [Fact]
    public async Task Refuser_la_confirmation_n_archive_rien_et_n_affiche_aucun_message()
    {
        var c = await CreerAvecAnneeAsync();
        c.Modal.ReponseConfirmation = false;

        await c.Vm.ArchiverAnneeCommand.ExecuteAsync(c.Vm.Annees[0]);

        Assert.Empty(c.Annees.Archivees);
        Assert.Null(c.Vm.MessageSucces);
        Assert.Null(c.Vm.MessageErreur);
    }

    [Fact]
    public async Task Une_verification_de_dependants_qui_echoue_donne_le_message_d_archivage_de_l_option()
    {
        var c = await CreerAvecAnneeAsync();
        c.Dependants.Echec = new InvalidOperationException("no such table");

        await c.Vm.ArchiverAnneeCommand.ExecuteAsync(c.Vm.Annees[0]);

        Assert.Equal("L'archivage de l'année scolaire n'a pas pu aboutir. Rien n'a été modifié.", c.Vm.MessageErreur);
        Assert.Empty(c.Modal.Confirmations);
    }

    [Fact]
    public async Task Archiver_une_periode_utilisee_est_refuse_avec_le_nombre_d_evaluations()
    {
        var annee = Annee("2026-2027", Debut2026, Fin2027);
        var periode = new PeriodeNotationApiDto(Guid.NewGuid(), annee.Id, "Trimestre 1", Debut2026, new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc), false, false);
        var c = await CreerAsync((a, p) => { a.Annees.Add(annee); p.Periodes.Add(periode); });
        c.Dependants.Periode = new DependantsArchivage([new ElementDependant("évaluation", "évaluations", 14)]);

        await c.Vm.ArchiverPeriodeCommand.ExecuteAsync(c.Vm.Periodes[0]);

        Assert.Equal("La période Trimestre 1 contient 14 évaluations : elle ne peut pas être archivée.", c.Vm.MessageErreur);
        Assert.Empty(c.Periodes.Archivees);
    }

    [Fact]
    public async Task Archiver_une_periode_libre_la_retire_de_la_liste_avec_un_message_de_succes()
    {
        var annee = Annee("2026-2027", Debut2026, Fin2027);
        var periode = new PeriodeNotationApiDto(Guid.NewGuid(), annee.Id, "Trimestre 1", Debut2026, new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc), false, false);
        var c = await CreerAsync((a, p) => { a.Annees.Add(annee); p.Periodes.Add(periode); });
        c.Modal.ReponseConfirmation = true;

        await c.Vm.ArchiverPeriodeCommand.ExecuteAsync(c.Vm.Periodes[0]);

        Assert.Equal([periode.Id], c.Periodes.Archivees);
        Assert.Equal("La période « Trimestre 1 » est archivée.", c.Vm.MessageSucces);
        Assert.Empty(c.Vm.Periodes);
    }

    // ---------- Modification ----------

    [Fact]
    public async Task Modifier_une_annee_ouvre_la_modale_et_recharge_la_liste_quand_elle_est_enregistree()
    {
        var c = await CreerAvecAnneeAsync();
        c.Modal.Resultat = true;
        var lecturesAvant = c.Annees.NombreLectures;

        await c.Vm.ModifierAnneeCommand.ExecuteAsync(c.Vm.Annees[0]);

        Assert.IsType<ModifierAnneeScolaireViewModel>(c.Modal.DerniereModale);
        Assert.True(c.Annees.NombreLectures > lecturesAvant);
        Assert.Equal("L'année scolaire 2026-2027 est modifiée.", c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Annuler_la_modale_de_modification_ne_change_rien()
    {
        var c = await CreerAvecAnneeAsync();
        c.Modal.Resultat = null;

        await c.Vm.ModifierAnneeCommand.ExecuteAsync(c.Vm.Annees[0]);

        Assert.Null(c.Vm.MessageSucces);
    }

    // ---------- Droits ----------

    [Fact]
    public async Task Sans_aucune_permission_la_section_est_en_lecture_seule_et_les_actions_sont_refusees_clairement()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);
        var c = await CreerAvecAnneeAsync();

        Assert.True(c.Vm.EstEnLectureSeule);
        Assert.False(c.Vm.PeutCreerAnnee);
        Assert.False(c.Vm.PeutAjouterAnnee);

        await c.Vm.ArchiverAnneeCommand.ExecuteAsync(c.Vm.Annees[0]);

        Assert.Equal("Vous n'avez pas le droit d'archiver une année scolaire. Demandez à un administrateur de le faire.", c.Vm.MessageErreur);
        Assert.Empty(c.Annees.Archivees);
    }

    [Fact]
    public async Task Une_seule_permission_suffit_a_quitter_la_lecture_seule_pour_les_actions_correspondantes()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Directeur", [CodesPermission.AnneeScolaireCreer]);
        var c = await CreerAvecAnneeAsync();

        Assert.False(c.Vm.EstEnLectureSeule);
        Assert.True(c.Vm.PeutCreerAnnee);
        Assert.False(c.Vm.PeutModifierAnnee);
        Assert.False(c.Vm.PeutCreerPeriode);
        Assert.False(c.Vm.PeutAjouterPeriode);
    }
}
