using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Fiche Élève (RAPPORT.md §106) : identité relue en base, sections INDÉPENDANTES (chargement, vide, erreur sans détail technique), chargement paresseux de Notes et Présences,
/// alertes calculées, navigation, droits d'ACTION seulement (la consultation reste ouverte à tous les rôles).</summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesFicheViewModelTests
{
    private static readonly DateTime Aujourdhui = FicheEleveFabrique.Aujourdhui;

    // ----- Identité -----

    [Fact]
    public async Task L_identite_affichee_vient_de_la_base_adresse_lieu_et_age_compris()
    {
        try
        {
            var (vm, _, _, dto) = await FicheEleveFabrique.CreerAsync();

            Assert.Equal("Awa Kader", vm.NomAffiche);
            Assert.Equal("AK", vm.InitialesAffichees);
            Assert.Equal("NE-0042", vm.MatriculeAffiche);
            Assert.Equal("09/04/2012 (14 ans)", vm.DateNaissanceAffichee);
            Assert.Equal("Féminin", vm.SexeAffiche);
            Assert.Equal("Niamey", vm.LieuNaissanceAffiche);
            Assert.Equal("École Bonkaney 2", vm.EtablissementPrecedentAffiche);
            Assert.Equal("Quartier Boukoki, Niamey", vm.AdresseAffichee);
            Assert.Equal("/photos/awa.jpg", vm.PhotoChemin);
            Assert.True(vm.FicheAffichable);
            Assert.False(vm.EstChargement);
            Assert.Equal(dto.NumeroMatricule, vm.MatriculeAffiche);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Une_adresse_absente_s_affiche_comme_un_tiret_jamais_comme_une_adresse_inventee()
    {
        try
        {
            SessionUtilisateur.Fermer();
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var dto = FicheEleveFabrique.Eleve(adresse: null);
            ContexteFicheEleve.Prochain = FicheEleveFabrique.Ligne(dto);
            var vm = new ElevesFicheViewModel(
                new FauxServiceFicheEleve { Eleve = dto }, new FauxEleveRepositoryFiche(), new FauxStatutEleveRepositoryFiche(), new FausseServicePhotoFiche(),
                new FauxTuteurRepositoryFiche(), new FauxEleveTuteurRepositoryFiche(), new FauxPresenceRepositoryFiche(), () => Aujourdhui);
            await vm.ChargementInitial;

            Assert.Equal("—", vm.AdresseAffichee);
            Assert.DoesNotContain("Boukoki", vm.AdresseAffichee);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Le_dossier_est_relu_en_base_meme_quand_la_navigation_n_a_transmis_qu_une_identite_partielle()
    {
        // L'écran Présences transmettait un élève sans date de naissance ni sexe : la fiche affichait des vides et « Modifier » partait de valeurs vides.
        try
        {
            SessionUtilisateur.Fermer();
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var dto = FicheEleveFabrique.Eleve();
            ContexteFicheEleve.Prochain = new EleveLigne(dto.Id, dto.Prenom, dto.Nom, dto.NumeroMatricule, dto.Actif);
            var vm = new ElevesFicheViewModel(
                new FauxServiceFicheEleve { Eleve = dto }, new FauxEleveRepositoryFiche(), new FauxStatutEleveRepositoryFiche(), new FausseServicePhotoFiche(),
                new FauxTuteurRepositoryFiche(), new FauxEleveTuteurRepositoryFiche(), new FauxPresenceRepositoryFiche(), () => Aujourdhui);
            await vm.ChargementInitial;

            Assert.Equal("09/04/2012 (14 ans)", vm.DateNaissanceAffichee);
            Assert.Equal("Féminin", vm.SexeAffiche);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Sans_eleve_transmis_la_fiche_le_dit_au_lieu_d_inventer_un_eleve_de_demonstration()
    {
        try
        {
            SessionUtilisateur.Fermer();
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            ContexteFicheEleve.Prochain = null;
            var vm = new ElevesFicheViewModel(
                new FauxServiceFicheEleve(), new FauxEleveRepositoryFiche(), new FauxStatutEleveRepositoryFiche(), new FausseServicePhotoFiche(),
                new FauxTuteurRepositoryFiche(), new FauxEleveTuteurRepositoryFiche(), new FauxPresenceRepositoryFiche(), () => Aujourdhui);
            await vm.ChargementInitial;

            Assert.Equal("Aucun élève n'est sélectionné. Ouvrez une fiche depuis la liste des élèves.", vm.ErreurIdentite);
            Assert.False(vm.FicheAffichable);
            Assert.DoesNotContain("Aminata", vm.NomAffiche);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Session_fermee_la_fiche_ne_lit_rien_et_demande_de_se_reconnecter()
    {
        try
        {
            SessionUtilisateur.Fermer();
            var dto = FicheEleveFabrique.Eleve();
            var service = new FauxServiceFicheEleve { Eleve = dto };
            ContexteFicheEleve.Prochain = FicheEleveFabrique.Ligne(dto);
            var vm = new ElevesFicheViewModel(
                service, new FauxEleveRepositoryFiche(), new FauxStatutEleveRepositoryFiche(), new FausseServicePhotoFiche(),
                new FauxTuteurRepositoryFiche(), new FauxEleveTuteurRepositoryFiche(), new FauxPresenceRepositoryFiche(), () => Aujourdhui);
            await vm.ChargementInitial;

            Assert.Equal("Votre session n'est plus ouverte. Reconnectez-vous pour consulter ce dossier.", vm.ErreurIdentite);
            Assert.Empty(service.Appels);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Un_dossier_introuvable_est_signale_clairement()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync(s => s.Eleve = null);

            Assert.Contains("introuvable", vm.ErreurIdentite);
            Assert.Contains("synchronisation", vm.ErreurIdentite);
            Assert.False(vm.FicheAffichable);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Une_panne_de_lecture_de_l_identite_n_affiche_aucun_detail_technique()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync(s => s.Pannes.Add("Eleve"));

            Assert.NotNull(vm.ErreurIdentite);
            Assert.DoesNotContain("Panne simulée", vm.ErreurIdentite);
            Assert.DoesNotContain("InvalidOperation", vm.ErreurIdentite);
            Assert.Contains("Awa Kader", vm.ErreurIdentite);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    // ----- Sections indépendantes -----

    [Fact]
    public async Task Les_sections_de_la_vue_d_ensemble_se_chargent_depuis_la_base_par_eleve()
    {
        try
        {
            var (vm, service, _, _) = await FicheEleveFabrique.CreerAsync(s =>
            {
                s.Tuteurs = [FicheEleveFabrique.Tuteur()];
                s.Scolarite = new ScolariteEleve(Guid.NewGuid(), "3ème A", "2026-2027", new DateTime(2026, 9, 1), []);
                s.Finances = new FinancesEleve([FicheEleveFabrique.Echeancier("Scolarité", 150000m, 100000m, Aujourdhui.AddDays(10))], []);
                s.Documents = [new DocumentFiche(Guid.NewGuid(), "Acte de naissance", true, true)];
            });

            Assert.True(vm.Tuteurs.ADonnees);
            Assert.Equal("Fatima Souleymane", vm.Tuteurs.Donnees![0].Nom);
            Assert.Equal("3ème A", vm.ClasseAffichee);
            Assert.True(vm.Finances.ADonnees);
            Assert.Equal("100 000", vm.Finances.Donnees!.MontantPaye);
            Assert.Equal("1 sur 1 pièce fournie", vm.Documents.Donnees!.Resume);
            Assert.True(vm.Statut.ADonnees);
            Assert.Equal(1, service.Appels["Tuteurs"]);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Une_panne_sur_une_section_ne_vide_pas_les_autres_et_ne_montre_aucun_detail_technique()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync(s =>
            {
                s.Tuteurs = [FicheEleveFabrique.Tuteur()];
                s.Finances = new FinancesEleve([FicheEleveFabrique.Echeancier("Scolarité", 150000m, 0m, Aujourdhui.AddDays(10))], []);
                s.Pannes.Add("Tuteurs");
                s.Pannes.Add("Documents");
            });

            Assert.True(vm.Tuteurs.AErreur);
            Assert.Equal("Les tuteurs de Awa Kader n'ont pas pu être chargés.", vm.Tuteurs.MessageErreur);
            Assert.True(vm.Documents.AErreur);
            Assert.DoesNotContain("Panne simulée", vm.Documents.MessageErreur);
            // Les autres sections, elles, sont intactes.
            Assert.True(vm.Finances.ADonnees);
            Assert.True(vm.Statut.ADonnees);
            Assert.True(vm.FicheAffichable);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Une_panne_de_lecture_ne_se_fait_pas_passer_pour_une_absence_de_donnees()
    {
        try
        {
            var (vmPanne, _, _, _) = await FicheEleveFabrique.CreerAsync(s => s.Pannes.Add("Tuteurs"));
            var (vmVide, _, _, _) = await FicheEleveFabrique.CreerAsync();

            Assert.False(vmPanne.Tuteurs.EstVide);
            Assert.True(vmPanne.Tuteurs.AErreur);
            Assert.True(vmVide.Tuteurs.EstVide);
            Assert.Equal("Aucun tuteur enregistré pour cet élève.", vmVide.Tuteurs.MessageVide);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Reessayer_relit_la_section_en_echec()
    {
        try
        {
            var (vm, service, _, _) = await FicheEleveFabrique.CreerAsync(s => s.Pannes.Add("Finances"));
            Assert.True(vm.Finances.AErreur);

            service.Pannes.Remove("Finances");
            service.Finances = new FinancesEleve([FicheEleveFabrique.Echeancier("Cantine", 20000m, 0m, null)], []);
            await vm.Finances.ReessayerCommand.ExecuteAsync(null);

            Assert.True(vm.Finances.ADonnees);
            Assert.Equal("Cantine", vm.Finances.Donnees!.Lignes[0].Frais);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    // ----- Notes et Présences : chargement paresseux, période -----

    [Fact]
    public async Task Notes_et_presences_ne_sont_lues_qu_a_la_premiere_ouverture_de_leur_onglet()
    {
        try
        {
            var periode = FicheEleveFabrique.Periode("Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 20), enCours: true);
            var (vm, service, _, _) = await FicheEleveFabrique.CreerAsync(s => s.Periodes = [periode]);

            Assert.False(service.Appels.ContainsKey("Notes"));
            Assert.False(service.Appels.ContainsKey("Presences"));

            vm.OngletIndex = OngletsFiche.Notes;
            await vm.ChargementOnglet;
            Assert.Equal(1, service.Appels["Notes"]);
            Assert.Equal(periode.Id, service.DernierePeriodeNotes);

            vm.OngletIndex = OngletsFiche.Presences;
            await vm.ChargementOnglet;
            vm.OngletIndex = OngletsFiche.Notes;
            await vm.ChargementOnglet;

            Assert.Equal(1, service.Appels["Notes"]);
            Assert.Equal(1, service.Appels["Presences"]);
            Assert.Equal(periode.Id, service.DernierePeriodePresences!.Id);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Changer_de_periode_relit_les_notes_de_cette_periode()
    {
        try
        {
            var t1 = FicheEleveFabrique.Periode("Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 20), enCours: true);
            var t2 = FicheEleveFabrique.Periode("Trimestre 2", new DateTime(2027, 1, 5), new DateTime(2027, 3, 30));
            var (vm, service, _, _) = await FicheEleveFabrique.CreerAsync(s => s.Periodes = [t1, t2]);

            Assert.Equal("Trimestre 1 (en cours)", vm.PeriodeSelectionnee!.ToString());
            vm.OngletIndex = OngletsFiche.Notes;
            await vm.ChargementOnglet;

            vm.PeriodeSelectionnee = vm.Periodes.Single(p => p.Id == t2.Id);
            await vm.ChargementOnglet;

            Assert.Equal(2, service.Appels["Notes"]);
            Assert.Equal(t2.Id, service.DernierePeriodeNotes);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Sans_periode_configuree_les_notes_le_disent_au_lieu_de_montrer_des_notes_inventees()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync();
            vm.OngletIndex = OngletsFiche.Notes;
            await vm.ChargementOnglet;

            Assert.True(vm.Notes.EstVide);
            Assert.Equal("Aucune période de notation n'est configurée pour l'année de cet élève.", vm.Notes.MessageVide);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Une_panne_des_notes_est_propre_a_l_onglet_Notes()
    {
        try
        {
            var periode = FicheEleveFabrique.Periode("Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 20), enCours: true);
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync(s =>
            {
                s.Periodes = [periode];
                s.Pannes.Add("Notes");
            });
            vm.OngletIndex = OngletsFiche.Notes;
            await vm.ChargementOnglet;

            Assert.True(vm.Notes.AErreur);
            Assert.Equal("Les notes de Awa Kader n'ont pas pu être chargées.", vm.Notes.MessageErreur);
            Assert.True(vm.Finances.ADonnees || vm.Finances.EstVide);
            Assert.False(vm.Finances.AErreur);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Le_bulletin_complet_n_est_possible_que_si_un_bulletin_existe_et_navigue_vers_lui()
    {
        try
        {
            var bulletinId = Guid.NewGuid();
            var periode = FicheEleveFabrique.Periode("Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 20), enCours: true);
            var (vm, service, _, dto) = await FicheEleveFabrique.CreerAsync(s => s.Periodes = [periode]);
            vm.OngletIndex = OngletsFiche.Notes;
            await vm.ChargementOnglet;
            Assert.False(vm.VoirBulletinCommand.CanExecute(null));

            service.Notes = new NotesEleve(new BulletinFiche(bulletinId, StatutBulletin.Genere, [], 13.6m, 12m, 6, 40, null, null), []);
            await vm.Notes.ChargerAsync();
            vm.VoirBulletinCommand.NotifyCanExecuteChanged();
            string? route = null;
            vm.NavigationDemandee += (_, r) => route = r;

            Assert.True(vm.VoirBulletinCommand.CanExecute(null));
            vm.VoirBulletinCommand.Execute(null);

            Assert.Equal("bulletin", route);
            Assert.Equal((bulletinId, dto.Id), ContexteBulletin.Prochain);
            ContexteBulletin.Prochain = null;
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    // ----- Alertes -----

    [Fact]
    public async Task Les_alertes_sont_calculees_a_partir_des_donnees_reelles_avec_leur_lien()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync(s =>
            {
                s.Finances = new FinancesEleve([FicheEleveFabrique.Echeancier("Scolarité", 150000m, 0m, Aujourdhui.AddDays(-12))], []);
                s.Documents = [new DocumentFiche(Guid.NewGuid(), "Acte de naissance", true, false)];
                s.Signaux = new SignauxEleve(2, [], false);
            });

            var titres = vm.Alertes.Donnees!.Select(a => a.Titre).ToList();
            Assert.Contains("Paiement en retard : Scolarité", titres);
            Assert.Contains("2 absences ou retards à justifier", titres);
            Assert.Contains("1 pièce obligatoire manquante", titres);
            Assert.Contains("Aucun tuteur enregistré", titres);
            Assert.Equal(OngletsFiche.Finances, vm.Alertes.Donnees!.First(a => a.Titre.StartsWith("Paiement")).OngletCible);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Marquer_une_piece_fournie_met_a_jour_le_tableau_le_compteur_et_les_alertes()
    {
        try
        {
            var acte = Guid.NewGuid();
            var (vm, service, _, _) = await FicheEleveFabrique.CreerAsync(
                s => s.Documents = [new DocumentFiche(acte, "Acte de naissance", true, false), new DocumentFiche(Guid.NewGuid(), "Photo d'identité", false, false)],
                permissions: [.. FicheEleveFabrique.PermissionsConsultation, "document_eleve.creer"]);
            Assert.True(vm.PeutGererPieces);
            Assert.Equal("0 / 2", vm.Documents.Donnees!.Compteur);
            Assert.Contains("1 pièce obligatoire manquante", vm.Alertes.Donnees!.Select(a => a.Titre));

            await vm.MarquerPieceFournieCommand.ExecuteAsync(vm.Documents.Donnees.Pieces[0]);

            var piece = vm.Documents.Donnees!.Pieces[0];
            Assert.True(piece.Fourni);
            Assert.Equal("Fournie", piece.Libelle);
            Assert.Equal("12/09/2026", piece.ReceptionLe);
            Assert.Equal("Aïcha Moussa", piece.ReceptionPar);
            Assert.Equal("1 / 2", vm.Documents.Donnees.Compteur);
            Assert.DoesNotContain("1 pièce obligatoire manquante", vm.Alertes.Donnees!.Select(a => a.Titre));

            // Le retrait demande une confirmation sur place ; « Garder » n'enlève rien.
            vm.DemanderRetraitPieceCommand.Execute(piece);
            Assert.Same(piece, vm.PieceARetirer);
            vm.AbandonnerRetraitPieceCommand.Execute(null);
            Assert.True(vm.Documents.Donnees!.Pieces[0].Fourni);

            vm.DemanderRetraitPieceCommand.Execute(vm.Documents.Donnees.Pieces[0]);
            await vm.ConfirmerRetraitPieceCommand.ExecuteAsync(null);
            Assert.False(vm.Documents.Donnees!.Pieces[0].Fourni);
            Assert.Equal("—", vm.Documents.Donnees.Pieces[0].ReceptionLe);
            Assert.Null(vm.PieceARetirer);
            Assert.Equal(2, service.Appels["DefinirPiece"]);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Theory]
    [InlineData(false, true)]   // consultation seule : pas de bouton
    [InlineData(true, false)]   // dossier archivé : lecture seule
    public async Task Sans_le_droit_ou_sur_un_dossier_archive_les_pieces_se_consultent_seulement(bool droit, bool actif)
    {
        try
        {
            var acte = Guid.NewGuid();
            var (vm, service, _, _) = await FicheEleveFabrique.CreerAsync(
                s => s.Documents = [new DocumentFiche(acte, "Acte de naissance", true, false)], actif: actif,
                permissions: droit ? [.. FicheEleveFabrique.PermissionsConsultation, "document_eleve.creer"] : FicheEleveFabrique.PermissionsConsultation);
            Assert.False(vm.PeutGererPieces);

            await vm.MarquerPieceFournieCommand.ExecuteAsync(vm.Documents.Donnees!.Pieces[0]);

            Assert.False(service.Appels.ContainsKey("DefinirPiece"));
            Assert.False(vm.Documents.Donnees!.Pieces[0].Fourni);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Sans_aucun_motif_d_alerte_l_etat_est_vide_et_le_dit()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync(s => s.Tuteurs = [FicheEleveFabrique.Tuteur()]);

            Assert.True(vm.Alertes.EstVide);
            Assert.Equal("Aucune alerte : tout est en ordre pour cet élève.", vm.Alertes.MessageVide);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Une_lecture_en_echec_ne_produit_aucune_alerte_inventee()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync(s => s.Pannes.Add("Finances"));

            Assert.DoesNotContain(vm.Alertes.Donnees ?? [], a => a.Titre.StartsWith("Paiement"));
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    // ----- Navigation et petites actions -----

    [Fact]
    public async Task Le_fil_d_ariane_est_cliquable_et_suit_le_nom_de_l_eleve()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync();
            string? route = null;
            vm.NavigationDemandee += (_, r) => route = r;

            Assert.Equal(["Élèves", "Awa Kader"], vm.FilAriane.Select(m => m.Texte).ToArray());

            vm.SurMaillonFilAriane(vm.FilAriane[1]);
            Assert.Null(route);
            vm.SurMaillonFilAriane(vm.FilAriane[0]);
            Assert.Equal("eleves", route);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Voir_le_recu_pose_le_contexte_et_navigue()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync();
            string? route = null;
            vm.NavigationDemandee += (_, r) => route = r;
            var recuId = Guid.NewGuid();

            vm.VoirRecuCommand.Execute(recuId);
            Assert.Equal("recu", route);
            Assert.Equal(recuId, ContexteRecu.Prochain);

            route = null;
            vm.VoirRecuCommand.Execute(null);
            Assert.Null(route);
            ContexteRecu.Prochain = null;
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task L_emploi_du_temps_n_est_proposee_que_si_l_eleve_a_une_classe()
    {
        try
        {
            var (sans, _, _, _) = await FicheEleveFabrique.CreerAsync();
            Assert.False(sans.VoirEmploiDuTempsCommand.CanExecute(null));

            var classeId = Guid.NewGuid();
            var (avec, _, _, _) = await FicheEleveFabrique.CreerAsync(s => s.Scolarite = new ScolariteEleve(classeId, "3ème A", "2026-2027", null, []));
            Assert.True(avec.VoirEmploiDuTempsCommand.CanExecute(null));
            string? route = null;
            avec.NavigationDemandee += (_, r) => route = r;
            avec.VoirEmploiDuTempsCommand.Execute(null);

            Assert.Equal("classes-emploi-du-temps", route);
            Assert.Equal((classeId, "3ème A"), ContexteEmploiDuTempsClasse.Prochain);
            ContexteEmploiDuTempsClasse.Prochain = null;
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Copier_un_numero_demande_la_copie_puis_annonce_le_resultat()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync();
            string? copie = null;
            vm.CopieDemandee += (_, texte) => copie = texte;

            vm.CopierNumeroCommand.Execute("+227 90 12 34 56");
            Assert.Equal("+227 90 12 34 56", copie);

            vm.SignalerResultatCopie(true, "+227 90 12 34 56");
            Assert.Equal("Numéro copié dans le presse-papiers.", vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);

            vm.SignalerResultatCopie(false, "+227 90 12 34 56");
            Assert.Null(vm.MessageConfirmation);
            Assert.Equal("Le numéro n'a pas pu être copié. Sélectionnez-le à la main : +227 90 12 34 56.", vm.MessageEchec);

            vm.FermerMessagesCommand.Execute(null);
            Assert.False(vm.AUnEchec);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Les_liens_d_alerte_ouvrent_l_onglet_cible()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync();

            vm.AllerAOngletCommand.Execute(OngletsFiche.Documents);
            Assert.Equal(OngletsFiche.Documents, vm.OngletIndex);
            vm.AllerAOngletCommand.Execute(null);
            Assert.Equal(OngletsFiche.Documents, vm.OngletIndex);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Le_mode_compact_est_l_inverse_du_mode_large()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync();
            Assert.True(vm.EstLarge);

            vm.EstCompact = true;
            Assert.False(vm.EstLarge);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    // ----- Droits : consultation ouverte, actions gardées -----

    [Fact]
    public async Task Sans_aucune_permission_seule_l_identite_reste_visible_et_les_actions_sont_masquees()
    {
        try
        {
            var periode = FicheEleveFabrique.Periode("Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 20), enCours: true);
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync(
                s =>
                {
                    s.Periodes = [periode];
                    s.Finances = new FinancesEleve([FicheEleveFabrique.Echeancier("Scolarité", 150000m, 50000m, Aujourdhui.AddDays(5))], []);
                },
                permissions: []);
            vm.OngletIndex = OngletsFiche.Notes;
            await vm.ChargementOnglet;
            vm.OngletIndex = OngletsFiche.Presences;
            await vm.ChargementOnglet;

            // RAPPORT.md §148 : l'identité reste visible, chaque autre section exige sa permission de consultation.
            Assert.True(vm.FicheAffichable);
            Assert.False(vm.VoitNotes);
            Assert.False(vm.VoitPresences);
            Assert.False(vm.VoitFinances);
            Assert.False(vm.VoitDocuments);
            Assert.False(vm.VoitTuteurs);
            Assert.False(vm.Notes.AErreur);
            Assert.False(vm.Presences.AErreur);
            // Les ACTIONS, elles, exigent leur permission.
            Assert.False(vm.PeutModifier);
            Assert.False(vm.PeutChangerStatut);
            Assert.False(vm.PeutAjouterTuteur);
            Assert.False(vm.PeutLierTuteur);
            Assert.False(vm.PeutEnregistrerPaiement);
            Assert.False(vm.PeutAssignerFrais);
            Assert.False(vm.PeutJustifier);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Chaque_action_est_proposee_a_qui_detient_sa_permission()
    {
        try
        {
            var (vm, _, _, _) = await FicheEleveFabrique.CreerAsync(permissions:
            [
                CodesPermission.EleveModifier, CodesPermission.EleveChangerStatut, CodesPermission.PaiementCreer, CodesPermission.PresenceJustifier,
            ]);

            Assert.True(vm.PeutModifier);
            Assert.True(vm.PeutChangerStatut);
            Assert.True(vm.PeutEnregistrerPaiement);
            Assert.True(vm.PeutJustifier);
            Assert.False(vm.PeutAssignerFrais);
            Assert.False(vm.PeutAjouterTuteur);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Une_action_sans_permission_donne_un_message_clair_au_lieu_de_s_executer()
    {
        try
        {
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(permissions: []);

            await vm.ModifierCommand.ExecuteAsync(null);
            Assert.Equal("Vous n'avez pas le droit de modifier un élève. Demandez à un administrateur de le faire.", vm.MessageEchec);

            await vm.EnregistrerPaiementCommand.ExecuteAsync(null);
            Assert.Equal("Vous n'avez pas le droit d'enregistrer un paiement. Demandez à un administrateur de le faire.", vm.MessageEchec);

            await vm.AssignerFraisCommand.ExecuteAsync(null);
            Assert.Equal("Vous n'avez pas le droit d'assigner un frais. Demandez à un administrateur de le faire.", vm.MessageEchec);

            await vm.AjouterTuteurCommand.ExecuteAsync(null);
            Assert.Equal("Vous n'avez pas le droit d'ajouter un tuteur. Demandez à un administrateur de le faire.", vm.MessageEchec);

            await vm.LierTuteurCommand.ExecuteAsync(null);
            Assert.Equal("Vous n'avez pas le droit de lier un tuteur à un élève. Demandez à un administrateur de le faire.", vm.MessageEchec);

            Assert.Empty(eleves.Modifications);
            Assert.Null(ServiceModal.Instance.ModalActif);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    // ----- Construction par le conteneur -----

    [AvaloniaFact]
    public void Le_constructeur_sans_parametre_se_resout_par_le_conteneur_et_exige_une_session()
    {
        try
        {
            SessionUtilisateur.Fermer();
            ContexteFicheEleve.Prochain = null;

            var vm = new ElevesFicheViewModel();

            Assert.NotNull(vm.Tuteurs);
            Assert.NotNull(vm.Notes);
            Assert.False(vm.FicheAffichable);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    // ---------- Retour vers l'écran d'origine (2026-10-27 : il ramenait toujours à la liste des élèves) ----------

    private static ElevesFicheViewModel OuvrirFiche(GenieSoft.Client.Services.EleveApiDto dto) => new(
        new FauxServiceFicheEleve { Eleve = dto }, new FauxEleveRepositoryFiche(), new FauxStatutEleveRepositoryFiche(), new FausseServicePhotoFiche(),
        new FauxTuteurRepositoryFiche(), new FauxEleveTuteurRepositoryFiche(), new FauxPresenceRepositoryFiche(), () => Aujourdhui);

    [Fact]
    public async Task Ouverte_depuis_les_presences_la_fiche_y_ramene()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var dto = FicheEleveFabrique.Eleve();
            ContexteFicheEleve.Ouvrir(FicheEleveFabrique.Ligne(dto), new OrigineNavigation("presences", "Présences"));
            var vm = OuvrirFiche(dto);
            await vm.ChargementInitial;
            string? destination = null;
            vm.NavigationDemandee += (_, cible) => destination = cible;

            vm.RetourCommand.Execute(null);

            Assert.Equal("presences", destination);
            Assert.Equal("Retour à Présences", vm.LibelleRetour);
            Assert.Equal("Présences", vm.FilAriane[0].Texte);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task L_origine_survit_a_un_aller_retour_par_le_certificat()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var dto = FicheEleveFabrique.Eleve();
            var ligne = FicheEleveFabrique.Ligne(dto);
            ContexteFicheEleve.Ouvrir(ligne, new OrigineNavigation("presences", "Présences"));
            var premiere = OuvrirFiche(dto);
            await premiere.ChargementInitial;
            premiere.VoirCertificatCommand.Execute(null);
            GenieSoft.Client.Services.ContexteDocumentEleve.Prochain = null;

            // Le certificat rouvre la fiche en ne transmettant que l'élève.
            ContexteFicheEleve.Prochain = ligne;
            var seconde = OuvrirFiche(dto);
            await seconde.ChargementInitial;
            string? destination = null;
            seconde.NavigationDemandee += (_, cible) => destination = cible;

            seconde.RetourCommand.Execute(null);

            Assert.Equal("presences", destination);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Depuis_la_liste_le_retour_reste_la_liste_des_eleves()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var dto = FicheEleveFabrique.Eleve();
            ContexteFicheEleve.Ouvrir(FicheEleveFabrique.Ligne(dto), origine: null);
            var vm = OuvrirFiche(dto);
            await vm.ChargementInitial;
            string? destination = null;
            vm.NavigationDemandee += (_, cible) => destination = cible;

            vm.RetourCommand.Execute(null);

            Assert.Equal("eleves", destination);
            Assert.Equal("Retour à la liste des élèves", vm.LibelleRetour);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }
}
