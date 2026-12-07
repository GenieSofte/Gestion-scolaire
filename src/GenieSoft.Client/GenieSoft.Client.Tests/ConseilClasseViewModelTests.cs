using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>La modale « Conseil de classe » (RAPPORT.md §121) : les propositions automatiques du moteur, les écarts qui demandent un motif, les droits
/// (la direction décide, l'enseignant apprécie), chaque message mot pour mot, et l'enregistrement qui ne part qu'une fois toute la grille valide. Les chiffres
/// viennent de la classe du bulletin n° 1 (<see cref="ConstructeurDocumentBulletinTests.Bulletin1"/>) : six élèves classés 1er, 2e ex, 2e ex, 4e, 5e et 6e.</summary>
[Collection("État applicatif statique séquentiel")]
public class ConseilClasseViewModelTests : IDisposable
{
    public ConseilClasseViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly string[] Direction = [CodesPermission.BulletinGenerer, CodesPermission.NoteCreer];
    private static readonly string[] Enseignant = [CodesPermission.NoteCreer];

    private static readonly string[] Noms = ["Ibrahim Souley", "Moussa Ali", "Awa Kader", "Fati Sani", "Hadiza Bako", "Oumar Dan"];

    private sealed class Banc
    {
        public ApercuBulletinClasse Apercu { get; }
        public Guid IdEleve { get; }
        public FauxConseil Conseil { get; } = new();
        public FauxEtablissement Etablissement { get; } = new();
        public Exception? PanneApercu { get; set; }
        public ConseilClasseViewModel Vm { get; private set; } = null!;

        public Banc()
        {
            (Apercu, IdEleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        }

        /// <summary>L'élève classé à la position donnée dans le calcul : 0 = Ibrahim (4e), 1 = Moussa (1er), 4 = Hadiza (9,50), 5 = Oumar (4,10).</summary>
        public Guid Eleve(int index) => Apercu.Resultat.Eleves[index].EleveId;

        public LigneConseil Ligne(int index) => Vm.Lignes.Single(l => l.EleveId == Eleve(index));

        public async Task<ConseilClasseViewModel> OuvrirAsync()
        {
            var eleves = new FauxEleves(Apercu.Resultat.Eleves.Select((e, i) => new EleveApiDto(e.EleveId, $"M-{i}", Noms[i].Split(' ')[0], Noms[i].Split(' ')[1], Guid.NewGuid(), true)).ToList());
            var matieres = new FaussesMatieres(Apercu.Resultat.Eleve(IdEleve)!.Lignes.Select(l => new MatiereApiDto(l.MatiereId, l.Nom, null)).ToList());
            IServiceApercuBulletin apercu = PanneApercu is { } panne ? new ApercuQuiEchoue(panne) : new ApercuFixe(Apercu);
            Vm = new ConseilClasseViewModel(Guid.NewGuid(), Guid.NewGuid(), "6ème A", "Trimestre 1", apercu, eleves, matieres, Etablissement, Conseil);
            await Vm.Chargement;
            return Vm;
        }
    }

    private static async Task<Banc> OuvrirBancAsync(string[] permissions, Action<Banc>? preparer = null)
    {
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions);
        var banc = new Banc();
        preparer?.Invoke(banc);
        await banc.OuvrirAsync();
        return banc;
    }

    // =====================================================================================================
    // Chargement et propositions
    // =====================================================================================================

    [Fact]
    public async Task La_grille_suit_l_ordre_du_rang_puis_des_noms()
    {
        var banc = await OuvrirBancAsync(Direction);

        Assert.Equal(["Moussa Ali", "Awa Kader", "Fati Sani", "Ibrahim Souley", "Hadiza Bako", "Oumar Dan"], banc.Vm.Lignes.Select(l => l.Nom));
        Assert.Equal(["1", "2 ex", "2 ex", "4", "5", "6"], banc.Vm.Lignes.Select(l => l.Rang));
        Assert.Equal(["15,32", "12,00", "12,00", "10,99", "9,50", "4,10"], banc.Vm.Lignes.Select(l => l.Moyenne));
        Assert.Equal("Conseil de classe · 6ème A · Trimestre 1", banc.Vm.Titre);
        Assert.True(banc.Vm.AfficherContenu);
    }

    [Fact]
    public async Task Les_absences_viennent_des_presences()
    {
        var banc = await OuvrirBancAsync(Direction);

        Assert.Equal("4", banc.Ligne(0).Absences); // Ibrahim : 4 absences dans Bulletin1
        Assert.Equal("0", banc.Ligne(1).Absences);
    }

    [Fact]
    public async Task La_distinction_et_la_decision_partent_de_la_proposition_automatique()
    {
        var banc = await OuvrirBancAsync(Direction);

        var moussa = banc.Ligne(1); // 15,32
        Assert.Equal(("Encouragements", "Passe"), (moussa.Distinction, moussa.Decision));
        var hadiza = banc.Ligne(4); // 9,50
        Assert.Equal((LigneConseil.Aucun, "Redouble"), (hadiza.Distinction, hadiza.Decision));
        var awa = banc.Ligne(2); // 12,00
        Assert.Equal("Tableau d'honneur", awa.Distinction);
        Assert.All(banc.Vm.Lignes, l => Assert.False(l.EstEcart));
        Assert.Equal("6 élèves · aucune proposition modifiée", banc.Vm.ResumeEcarts);
    }

    [Fact]
    public async Task Les_listes_viennent_du_modele_de_la_classe_et_commencent_par_aucun()
    {
        var banc = await OuvrirBancAsync(Direction);
        var ligne = banc.Ligne(0);

        Assert.Equal(["—", "Bien", "Passable", "Mal", "Avertissement", "Blâme"], ligne.ChoixConduite);
        Assert.Equal(["—", "Avertissement", "Blâme"], ligne.ChoixTravail);
        Assert.Equal(["—", "Félicitations", "Encouragements", "Tableau d'honneur"], ligne.ChoixDistinction);
        Assert.Equal(["—", "Passe", "Redouble", "Exclu"], ligne.ChoixDecision);
        Assert.Equal(LigneConseil.Aucun, ligne.Conduite);
    }

    [Fact]
    public async Task Un_conseil_deja_enregistre_garde_ses_choix_meme_vides()
    {
        var banc = await OuvrirBancAsync(Direction, b =>
        {
            b.Conseil.Decisions.Add(new DecisionConseilApiDto(
                Guid.NewGuid(), b.Eleve(1), Guid.NewGuid(), Guid.NewGuid(), "Bien", "Blâme", null, null, "Peut mieux faire.", "Distinction retirée après le conseil."));
        });

        var moussa = banc.Ligne(1);

        Assert.Equal(("Bien", "Blâme", LigneConseil.Aucun, LigneConseil.Aucun), (moussa.Conduite, moussa.Travail, moussa.Distinction, moussa.Decision));
        Assert.Equal("Peut mieux faire.", moussa.AppreciationGenerale);
        Assert.True(moussa.EstEcart); // la proposition était « Encouragements » / « Passe »
        Assert.Equal("Distinction retirée après le conseil.", moussa.MotifEcart);
        Assert.Equal("6 élèves · 1 proposition modifiée", banc.Vm.ResumeEcarts);
    }

    [Fact]
    public async Task Un_choix_enregistre_qui_n_est_plus_dans_le_modele_reste_affiche()
    {
        var banc = await OuvrirBancAsync(Direction, b =>
        {
            b.Conseil.Decisions.Add(new DecisionConseilApiDto(Guid.NewGuid(), b.Eleve(1), Guid.NewGuid(), Guid.NewGuid(), "Excellente", null, "Encouragements", "Passe", null, null));
        });

        var moussa = banc.Ligne(1);

        Assert.Equal("Excellente", moussa.Conduite);
        Assert.Contains("Excellente", moussa.ChoixConduite);
    }

    [Fact]
    public async Task Une_classe_inconnue_est_dite_en_clair()
    {
        var banc = await OuvrirBancAsync(Direction, b => b.PanneApercu = new ApercuBulletinImpossibleException("La classe de ce bulletin est introuvable sur ce poste. Synchronisez, puis réessayez."));

        Assert.Equal("La classe de ce bulletin est introuvable sur ce poste. Synchronisez, puis réessayez.", banc.Vm.ErreurChargement);
        Assert.False(banc.Vm.AfficherContenu);
        Assert.Empty(banc.Vm.Lignes);
    }

    [Fact]
    public async Task Une_panne_de_lecture_ne_montre_jamais_le_texte_technique()
    {
        var banc = await OuvrirBancAsync(Direction, b => b.PanneApercu = new InvalidOperationException("SQLite error 5: 'database is locked'"));

        Assert.StartsWith("Le conseil de classe n'a pas pu être chargé.", banc.Vm.ErreurChargement);
        Assert.DoesNotContain("SQLite", banc.Vm.ErreurChargement);
    }

    // =====================================================================================================
    // Écarts et motif
    // =====================================================================================================

    [Fact]
    public async Task S_ecarter_de_la_proposition_demande_un_motif_et_le_dit_avec_le_nom_de_l_eleve()
    {
        var banc = await OuvrirBancAsync(Direction);
        var hadiza = banc.Ligne(4);
        hadiza.Decision = "Passe"; // la proposition était « Redouble »
        Assert.True(hadiza.EstEcart);
        Assert.Equal("la décision", hadiza.SujetEcart);
        Assert.Equal("6 élèves · 1 proposition modifiée", banc.Vm.ResumeEcarts);

        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Equal("Indiquez pourquoi la décision d'Hadiza Bako diffère de la proposition.", banc.Vm.MessageErreur);
        Assert.Equal("Indiquez pourquoi ce choix diffère de la proposition (10 caractères au moins).", hadiza.MotifErreur);
        Assert.Empty(banc.Conseil.DecisionsEnregistrees);
    }

    [Fact]
    public async Task Un_ecart_sur_la_distinction_le_dit_aussi()
    {
        var banc = await OuvrirBancAsync(Direction);
        banc.Ligne(1).Distinction = "Félicitations"; // la proposition était « Encouragements »

        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Equal("Indiquez pourquoi la distinction de Moussa Ali diffère de la proposition.", banc.Vm.MessageErreur);
        Assert.Empty(banc.Conseil.DecisionsEnregistrees);
    }

    [Fact]
    public async Task Revenir_a_la_proposition_supprime_l_exigence_du_motif()
    {
        var banc = await OuvrirBancAsync(Direction);
        var hadiza = banc.Ligne(4);
        hadiza.Decision = "Passe";
        hadiza.Decision = "Redouble";

        Assert.False(hadiza.EstEcart);
        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);
        Assert.Single(banc.Conseil.DecisionsEnregistrees);
    }

    // =====================================================================================================
    // Enregistrer le conseil
    // =====================================================================================================

    [Fact]
    public async Task Enregistrer_envoie_toute_la_grille_et_annonce_le_succes()
    {
        var banc = await OuvrirBancAsync(Direction);
        var moussa = banc.Ligne(1);
        moussa.Conduite = "Bien";
        moussa.AppreciationGenerale = "  Excellent trimestre. ";
        var hadiza = banc.Ligne(4);
        hadiza.Decision = "Passe";
        hadiza.MotifEcart = "Progrès remarquables en fin de période.";

        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        var envoyees = Assert.Single(banc.Conseil.DecisionsEnregistrees);
        Assert.Equal(6, envoyees.Count);
        var pourMoussa = envoyees.Single(d => d.EleveId == banc.Eleve(1));
        Assert.Equal(("Bien", null, "Encouragements", "Passe", "Excellent trimestre.", null),
            (pourMoussa.Conduite, pourMoussa.Travail, pourMoussa.Distinction, pourMoussa.Decision, pourMoussa.AppreciationGenerale, pourMoussa.MotifEcart));
        var pourHadiza = envoyees.Single(d => d.EleveId == banc.Eleve(4));
        Assert.Equal((null, "Passe", "Progrès remarquables en fin de période."), (pourHadiza.Distinction, pourHadiza.Decision, pourHadiza.MotifEcart));
        Assert.Equal("Conseil de classe de 6ème A enregistré (6 élèves, 1 proposition modifiée).", banc.Vm.MessageConfirmation);
        Assert.Null(banc.Vm.MessageErreur);
    }

    [Fact]
    public async Task Sans_aucun_ecart_le_message_le_dit()
    {
        var banc = await OuvrirBancAsync(Direction);

        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Equal("Conseil de classe de 6ème A enregistré (6 élèves, aucune proposition modifiée).", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Le_motif_ne_part_pas_quand_il_n_y_a_plus_d_ecart()
    {
        var banc = await OuvrirBancAsync(Direction);
        var hadiza = banc.Ligne(4);
        hadiza.Decision = "Passe";
        hadiza.MotifEcart = "Progrès remarquables en fin de période.";
        hadiza.Decision = "Redouble"; // retour à la proposition

        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Null(Assert.Single(banc.Conseil.DecisionsEnregistrees).Single(d => d.EleveId == banc.Eleve(4)).MotifEcart);
    }

    [Fact]
    public async Task Une_appreciation_generale_trop_longue_bloque_l_enregistrement()
    {
        var banc = await OuvrirBancAsync(Direction);
        banc.Ligne(0).AppreciationGenerale = new string('x', 301);

        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Equal("L'appréciation générale ne peut pas dépasser 300 caractères.", banc.Ligne(0).AppreciationErreur);
        Assert.Equal("Corrigez les champs signalés en rouge, puis réessayez.", banc.Vm.MessageErreur);
        Assert.Empty(banc.Conseil.DecisionsEnregistrees);
    }

    [Fact]
    public async Task Une_panne_garde_les_saisies_et_le_dit_sans_texte_technique()
    {
        var banc = await OuvrirBancAsync(Direction);
        banc.Ligne(0).Conduite = "Bien";
        banc.Conseil.Panne = new InvalidOperationException("SQLite error 5: 'database is locked'");

        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Equal("Le conseil de classe n'a pas été enregistré ; vos saisies restent à l'écran. Réessayez.", banc.Vm.MessageErreur);
        Assert.Equal("Bien", banc.Ligne(0).Conduite);
        Assert.Null(banc.Vm.MessageConfirmation);
        Assert.False(banc.Vm.EstEnCours);
    }

    [Fact]
    public async Task Un_refus_du_service_est_affiche_tel_quel()
    {
        var banc = await OuvrirBancAsync(Direction);
        banc.Conseil.Panne = new GenieSoft.Domain.Exceptions.DomainException("Cet élève n'est pas inscrit dans cette classe.");

        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Equal("Cet élève n'est pas inscrit dans cette classe.", banc.Vm.MessageErreur);
    }

    // =====================================================================================================
    // Droits
    // =====================================================================================================

    [Fact]
    public async Task L_enseignant_ne_decide_pas_et_arrive_sur_les_appreciations()
    {
        var banc = await OuvrirBancAsync(Enseignant);

        Assert.False(banc.Vm.PeutDecider);
        Assert.True(banc.Vm.PeutApprecier);
        Assert.True(banc.Vm.OngletAppreciations);
        Assert.False(banc.Vm.MontrerEnregistrerDecisions);
        Assert.True(banc.Vm.MontrerEnregistrerAppreciations);

        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Empty(banc.Conseil.DecisionsEnregistrees);
    }

    [Fact]
    public async Task Sans_aucun_droit_tout_est_en_lecture_seule()
    {
        var banc = await OuvrirBancAsync([]);

        Assert.False(banc.Vm.PeutDecider);
        Assert.False(banc.Vm.PeutApprecier);
        Assert.False(banc.Vm.MontrerEnregistrerDecisions);
        Assert.False(banc.Vm.MontrerEnregistrerAppreciations);
        Assert.Equal(6, banc.Vm.Lignes.Count); // la consultation reste ouverte

        await banc.Vm.EnregistrerAppreciationsCommand.ExecuteAsync(null);

        Assert.Empty(banc.Conseil.AppreciationsEnregistrees);
    }

    [Fact]
    public async Task La_direction_arrive_sur_les_decisions_et_peut_changer_d_onglet()
    {
        var banc = await OuvrirBancAsync(Direction);

        Assert.True(banc.Vm.OngletDecisions);
        Assert.True(banc.Vm.MontrerEnregistrerDecisions);
        banc.Vm.ChoisirAppreciationsCommand.Execute(null);
        Assert.True(banc.Vm.OngletAppreciations);
        Assert.True(banc.Vm.MontrerEnregistrerAppreciations);
        Assert.False(banc.Vm.MontrerEnregistrerDecisions);
        banc.Vm.ChoisirDecisionsCommand.Execute(null);
        Assert.True(banc.Vm.OngletDecisions);
    }

    // =====================================================================================================
    // Appréciations par matière
    // =====================================================================================================

    [Fact]
    public async Task Les_matieres_proposees_sont_celles_qui_ont_une_evaluation_retenue()
    {
        var banc = await OuvrirBancAsync(Enseignant);

        Assert.Contains(banc.Vm.Matieres, m => m.Nom == "Français");
        Assert.Contains(banc.Vm.Matieres, m => m.Nom == "Mathématiques");
        Assert.Equal(banc.Vm.Matieres.OrderBy(m => m.Nom, StringComparer.CurrentCultureIgnoreCase).Select(m => m.Nom), banc.Vm.Matieres.Select(m => m.Nom));
        Assert.NotNull(banc.Vm.MatiereSelectionnee);
        Assert.Equal(6, banc.Vm.LignesAppreciations.Count);
    }

    [Fact]
    public async Task Les_appreciations_deja_ecrites_se_lisent_matiere_par_matiere()
    {
        var banc = await OuvrirBancAsync(Enseignant, b =>
        {
            var francais = b.Apercu.Resultat.Eleve(b.IdEleve)!.Lignes.Single(l => l.Nom == "Français").MatiereId;
            b.Conseil.Appreciations.Add(new AppreciationMatiereApiDto(Guid.NewGuid(), b.IdEleve, francais, Guid.NewGuid(), "Bon travail en classe."));
        });

        banc.Vm.MatiereSelectionnee = banc.Vm.Matieres.Single(m => m.Nom == "Français");
        Assert.Equal("Bon travail en classe.", banc.Vm.LignesAppreciations.Single(l => l.EleveId == banc.IdEleve).Texte);

        banc.Vm.MatiereSelectionnee = banc.Vm.Matieres.Single(m => m.Nom == "Mathématiques");
        Assert.All(banc.Vm.LignesAppreciations, l => Assert.Equal(string.Empty, l.Texte));
    }

    [Fact]
    public async Task Changer_de_matiere_ne_perd_pas_ce_qui_est_tape()
    {
        var banc = await OuvrirBancAsync(Enseignant);
        banc.Vm.MatiereSelectionnee = banc.Vm.Matieres.Single(m => m.Nom == "Français");
        banc.Vm.LignesAppreciations.First().Texte = "En cours de saisie";

        banc.Vm.MatiereSelectionnee = banc.Vm.Matieres.Single(m => m.Nom == "Mathématiques");
        banc.Vm.MatiereSelectionnee = banc.Vm.Matieres.Single(m => m.Nom == "Français");

        Assert.Equal("En cours de saisie", banc.Vm.LignesAppreciations.First().Texte);
    }

    [Fact]
    public async Task Enregistrer_les_appreciations_envoie_la_matiere_et_annonce_le_nombre()
    {
        var banc = await OuvrirBancAsync(Enseignant);
        var francais = banc.Vm.Matieres.Single(m => m.Nom == "Français");
        banc.Vm.MatiereSelectionnee = francais;
        banc.Vm.LignesAppreciations[0].Texte = "Très bon élève.";
        banc.Vm.LignesAppreciations[1].Texte = "Doit fournir plus d'efforts.";

        await banc.Vm.EnregistrerAppreciationsCommand.ExecuteAsync(null);

        var (matiereId, saisies) = Assert.Single(banc.Conseil.AppreciationsEnregistrees);
        Assert.Equal(francais.Id, matiereId);
        Assert.Equal(6, saisies.Count);
        Assert.Equal(["Très bon élève.", "Doit fournir plus d'efforts."], saisies.Where(s => !string.IsNullOrWhiteSpace(s.Texte)).Select(s => s.Texte));
        Assert.Equal("2 appréciations enregistrées pour 6ème A · Français.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Une_seule_appreciation_s_accorde_au_singulier()
    {
        var banc = await OuvrirBancAsync(Enseignant);
        banc.Vm.MatiereSelectionnee = banc.Vm.Matieres.Single(m => m.Nom == "Français");
        banc.Vm.LignesAppreciations[0].Texte = "Très bon élève.";

        await banc.Vm.EnregistrerAppreciationsCommand.ExecuteAsync(null);

        Assert.Equal("1 appréciation enregistrée pour 6ème A · Français.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Une_appreciation_trop_longue_bloque_l_enregistrement()
    {
        var banc = await OuvrirBancAsync(Enseignant);
        banc.Vm.MatiereSelectionnee = banc.Vm.Matieres.First();
        banc.Vm.LignesAppreciations[2].Texte = new string('x', 201);

        await banc.Vm.EnregistrerAppreciationsCommand.ExecuteAsync(null);

        Assert.Equal("L'appréciation ne peut pas dépasser 200 caractères.", banc.Vm.LignesAppreciations[2].Erreur);
        Assert.Equal("Corrigez les appréciations signalées en rouge, puis réessayez.", banc.Vm.MessageErreur);
        Assert.Empty(banc.Conseil.AppreciationsEnregistrees);
    }

    [Fact]
    public async Task Une_panne_des_appreciations_garde_les_textes_et_le_dit()
    {
        var banc = await OuvrirBancAsync(Enseignant);
        banc.Vm.MatiereSelectionnee = banc.Vm.Matieres.First();
        banc.Vm.LignesAppreciations[0].Texte = "Très bon élève.";
        banc.Conseil.Panne = new InvalidOperationException("SQLite error 5: 'database is locked'");

        await banc.Vm.EnregistrerAppreciationsCommand.ExecuteAsync(null);

        Assert.Equal("Les appréciations n'ont pas été enregistrées ; vos textes restent à l'écran. Réessayez.", banc.Vm.MessageErreur);
        Assert.Equal("Très bon élève.", banc.Vm.LignesAppreciations[0].Texte);
    }

    // =====================================================================================================
    // Fermer
    // =====================================================================================================

    [Fact]
    public async Task Fermer_transmet_le_dernier_message_de_succes()
    {
        var banc = await OuvrirBancAsync(Direction);
        string? resultat = "non appelé";
        banc.Vm.Rattacher(r => resultat = r);
        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        banc.Vm.TerminerCommand.Execute(null);

        Assert.Equal("Conseil de classe de 6ème A enregistré (6 élèves, aucune proposition modifiée).", resultat);
    }

    [Fact]
    public async Task Fermer_sans_rien_enregistrer_ne_transmet_rien()
    {
        var banc = await OuvrirBancAsync(Direction);
        string? resultat = "non appelé";
        banc.Vm.Rattacher(r => resultat = r);

        banc.Vm.TerminerCommand.Execute(null);

        Assert.Null(resultat);
    }

    // =====================================================================================================
    // Rendu
    // =====================================================================================================

    [AvaloniaFact]
    public async Task La_grille_se_dessine_avec_les_listes_les_noms_et_la_proposition_en_cas_d_ecart()
    {
        var banc = await OuvrirBancAsync(Direction);
        banc.Ligne(4).Decision = "Passe";
        var vue = new ConseilClasseView { DataContext = banc.Vm };
        var fenetre = new Window { Width = 1100, Height = 900, Content = vue };
        fenetre.Show();

        var listes = vue.GetVisualDescendants().OfType<ComboBox>().Count();
        var textes = vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();

        Assert.True(listes >= 4, $"Listes de choix dessinées : {listes}.");
        Assert.Contains("Moussa Ali", textes);
        Assert.Contains("Oumar Dan", textes);
        Assert.Contains("6 élèves · 1 proposition modifiée", textes);
        Assert.Contains(textes, t => t is not null && t.StartsWith("Proposition automatique : distinction aucune · décision redouble"));
        Assert.True(vue.Bounds.Width > 0);
        await Task.CompletedTask;
    }

    // =====================================================================================================
    // Doubles
    // =====================================================================================================

    private sealed class ApercuFixe(ApercuBulletinClasse apercu) : IServiceApercuBulletin
    {
        public Task<ApercuBulletinClasse> CalculerAsync(Guid classeId, Guid periodeId, CancellationToken ct, Guid? matiereId = null, bool inclureNonValidees = false) => Task.FromResult(apercu);
    }

    private sealed class ApercuQuiEchoue(Exception erreur) : IServiceApercuBulletin
    {
        public Task<ApercuBulletinClasse> CalculerAsync(Guid classeId, Guid periodeId, CancellationToken ct, Guid? matiereId = null, bool inclureNonValidees = false) => Task.FromException<ApercuBulletinClasse>(erreur);
    }

    private sealed class FauxEleves(IReadOnlyList<EleveApiDto> eleves) : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult(eleves);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FaussesMatieres(IReadOnlyList<MatiereApiDto> matieres) : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => Task.FromResult(matieres);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    // =====================================================================================================
    // La note de conduite (spec 2026-11-06)
    // =====================================================================================================

    private static void AvecConduite(Banc b) => b.Etablissement.Etablissement = b.Etablissement.Etablissement with { NoteConduiteParDefaut = 18m };

    [Fact]
    public async Task Sans_conduite_par_defaut_la_note_de_conduite_n_apparait_pas()
    {
        var banc = await OuvrirBancAsync(Direction);

        Assert.False(banc.Ligne(1).AConduiteParDefaut);
        Assert.Null(banc.Ligne(1).VersSaisie().NoteConduite);
    }

    [Fact]
    public async Task Avec_un_defaut_la_note_part_du_defaut_et_la_vie_scolaire_est_resumee()
    {
        var banc = await OuvrirBancAsync(Direction, b =>
        {
            AvecConduite(b);
            b.Conseil.Sanctions[b.Eleve(1)] = 1;
        });

        var moussa = banc.Ligne(1);
        Assert.True(moussa.AConduiteParDefaut);
        Assert.Equal(18m, moussa.NoteConduite);
        Assert.False(moussa.EstBaisseConduite);
        Assert.Equal("0 absence non justifiée · 1 sanction", moussa.ResumeVieScolaire);
        Assert.Null(moussa.VersSaisie().NoteConduite);
    }

    [Fact]
    public async Task Une_baisse_sans_motif_bloque_l_enregistrement_puis_part_avec_son_motif()
    {
        var banc = await OuvrirBancAsync(Direction, AvecConduite);
        var moussa = banc.Ligne(1);

        moussa.NoteConduite = 14m;
        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.True(moussa.EstBaisseConduite);
        Assert.Equal("Indiquez le motif de la baisse de conduite.", moussa.MotifConduiteErreur);
        Assert.Equal("Indiquez le motif de la baisse de conduite de Moussa Ali.", banc.Vm.MessageErreur);
        Assert.Empty(banc.Conseil.DecisionsEnregistrees);

        moussa.MotifConduite = "Exclusion de trois jours";
        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        var saisie = Assert.Single(banc.Conseil.DecisionsEnregistrees).Single(s => s.EleveId == banc.Eleve(1));
        Assert.Equal((14m, "Exclusion de trois jours"), (saisie.NoteConduite, saisie.MotifConduite));
    }

    [Fact]
    public async Task Une_note_de_conduite_au_dessus_du_defaut_est_refusee_sous_son_champ()
    {
        var banc = await OuvrirBancAsync(Direction, AvecConduite);
        var moussa = banc.Ligne(1);

        moussa.NoteConduite = 19m;
        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Equal("La note de conduite doit être comprise entre 0 et 18.", moussa.NoteConduiteErreur);
        Assert.Empty(banc.Conseil.DecisionsEnregistrees);
    }

    [Fact]
    public async Task Une_baisse_de_conduite_deja_enregistree_est_reprise()
    {
        var banc = await OuvrirBancAsync(Direction, b =>
        {
            AvecConduite(b);
            b.Conseil.Decisions.Add(new DecisionConseilApiDto(Guid.NewGuid(), b.Eleve(1), Guid.NewGuid(), Guid.NewGuid(), null, null, "Encouragements", "Passe",
                null, null, NoteConduite: 12m, MotifConduite: "Absences répétées"));
        });

        var moussa = banc.Ligne(1);
        Assert.Equal((12m, "Absences répétées"), (moussa.NoteConduite, moussa.MotifConduite));
        Assert.True(moussa.EstBaisseConduite);
    }

    private sealed class FauxConseil : IConseilClasseRepository
    {
        public List<DecisionConseilApiDto> Decisions { get; } = [];
        public List<AppreciationMatiereApiDto> Appreciations { get; } = [];
        public List<IReadOnlyList<DecisionConseilSaisie>> DecisionsEnregistrees { get; } = [];
        public List<(Guid MatiereId, IReadOnlyList<AppreciationSaisie> Saisies)> AppreciationsEnregistrees { get; } = [];

        /// <summary>Quand elle est posée, tout enregistrement échoue avec cette exception.</summary>
        public Exception? Panne { get; set; }

        public Task<IReadOnlyList<DecisionConseilApiDto>> ObtenirDecisionsAsync(Guid classeId, Guid periodeId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DecisionConseilApiDto>>(Decisions);

        public Dictionary<Guid, int> Sanctions { get; } = [];

        public Task<IReadOnlyDictionary<Guid, int>> CompterSanctionsAsync(Guid classeId, Guid periodeId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<Guid, int>>(Sanctions);

        public Task<IReadOnlyList<AppreciationMatiereApiDto>> ObtenirAppreciationsAsync(Guid periodeId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AppreciationMatiereApiDto>>(Appreciations);

        public Task EnregistrerDecisionsAsync(Guid classeId, Guid periodeId, IReadOnlyList<DecisionConseilSaisie> decisions, CancellationToken ct)
        {
            if (Panne is { } panne)
            {
                return Task.FromException(panne);
            }

            DecisionsEnregistrees.Add(decisions);
            return Task.CompletedTask;
        }

        public Task EnregistrerAppreciationsAsync(Guid matiereId, Guid periodeId, IReadOnlyList<AppreciationSaisie> appreciations, CancellationToken ct)
        {
            if (Panne is { } panne)
            {
                return Task.FromException(panne);
            }

            AppreciationsEnregistrees.Add((matiereId, appreciations));
            return Task.CompletedTask;
        }
    }
}
