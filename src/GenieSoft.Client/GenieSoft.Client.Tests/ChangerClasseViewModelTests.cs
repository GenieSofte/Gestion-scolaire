using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Modals;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Modale « Changer de classe » (RAPPORT.md §223) : l'aperçu annonce l'effet (frais, notes), le motif et « J'ai compris » sont exigés,
/// le message de succès donne la nouvelle classe et le reste à payer ; la fiche élève l'ouvre et relit la scolarité.</summary>
[Collection("État applicatif statique séquentiel")]
public class ChangerClasseViewModelTests
{
    private static readonly ClassePossible QuatriemeB = new(Guid.NewGuid(), "4e B", 25, 40);
    private static readonly ClassePossible QuatriemeC = new(Guid.NewGuid(), "4e C", 40, 40);
    private static readonly ClassePossible TroisiemeA = new(Guid.NewGuid(), "3e A", 31, 40);

    private static readonly ApercuChangementClasse VersTroisieme =
        new("Awa Kader", "4e A", "3e A", false, 2, 100_000m, 125_000m, ["Scolarité : 100 000 FCFA, déjà payé en partie, nouveau tarif 125 000 FCFA"],
            [("Latin", 2)]);

    private const string Complete = "La classe 4e C est complète (40 / 40) : choisissez une autre classe ou augmentez sa capacité.";

    private sealed class FauxChangementClasse : IServiceChangementClasse
    {
        public IReadOnlyList<ClassePossible> Classes { get; set; } = [QuatriemeB, QuatriemeC, TroisiemeA];

        /// <summary>Aperçu par classe choisie ; peut lever le refus du service.</summary>
        public Func<Guid, ApercuChangementClasse> Apercu { get; set; } = id =>
            id == QuatriemeC.Id ? throw new DomainException(Complete)
            : id == TroisiemeA.Id ? VersTroisieme
            : new ApercuChangementClasse("Awa Kader", "4e A", "4e B", true, 2, null, null, [], []);

        public Exception? EchecChangement { get; set; }

        public List<(Guid ClasseId, string? Motif)> Changements { get; } = [];

        public Action? ApresChangement { get; set; }

        public Task<IReadOnlyList<ClassePossible>> ClassesPossiblesAsync(Guid eleveId, CancellationToken ct) => Task.FromResult(Classes);

        public Task<ApercuChangementClasse> ApercuAsync(Guid eleveId, Guid classeCibleId, CancellationToken ct)
        {
            try { return Task.FromResult(Apercu(classeCibleId)); }
            catch (Exception ex) { return Task.FromException<ApercuChangementClasse>(ex); }
        }

        public Task<ApercuChangementClasse> ChangerAsync(Guid eleveId, Guid classeCibleId, string? motif, CancellationToken ct)
        {
            if (EchecChangement is { } echec) return Task.FromException<ApercuChangementClasse>(echec);
            Changements.Add((classeCibleId, motif));
            ApresChangement?.Invoke();
            return ApercuAsync(eleveId, classeCibleId, ct);
        }
    }

    private static async Task<(ChangerClasseViewModel Vm, FauxChangementClasse Service, Func<bool?> Resultat)> OuvrirAsync(FauxChangementClasse? service = null)
    {
        service ??= new FauxChangementClasse();
        var vm = new ChangerClasseViewModel(Guid.NewGuid(), "Awa Kader", "4e A", service);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        await vm.Chargement;
        return (vm, service, () => resultat);
    }

    private static async Task ChoisirAsync(ChangerClasseViewModel vm, ClassePossible classe)
    {
        vm.Selection = vm.Classes.Single(c => c.Id == classe.Id);
        await vm.Chargement;
    }

    [Fact]
    public async Task Vers_un_autre_niveau_l_apercu_annonce_les_frais_et_les_notes_puis_le_succes_donne_le_reste_a_payer()
    {
        var (vm, service, resultat) = await OuvrirAsync();
        await ChoisirAsync(vm, TroisiemeA);

        Assert.Equal("Autre niveau : les frais pas encore payés passent au tarif de 3e A.", vm.TexteNiveau);
        Assert.Equal("Reste à payer : 100 000 FCFA → 125 000 FCFA.", vm.TexteResteAPayer);
        Assert.Equal("2 notes ne compteront pas à son bulletin en 3e A, qui n'a pas leur matière : Latin.", vm.TexteNotes);
        Assert.Equal("Ces frais gardent leur montant :\n• Scolarité : 100 000 FCFA, déjà payé en partie, nouveau tarif 125 000 FCFA\nDans l'onglet Finances de la fiche, accordez la différence en réduction si le nouveau tarif est plus bas, ou annulez un frais qui ne s'applique plus.", vm.TexteFraisAAjuster);

        await vm.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal(ServiceChangementClasseLocal.MessageMotifObligatoire, vm.MotifErreur);
        Assert.Equal("Cochez « J'ai compris » : ces notes ne compteront pas à son bulletin.", vm.NotesErreur);
        Assert.Empty(service.Changements);

        vm.Motif = "Erreur d'orientation";
        vm.NotesComprises = true;
        Assert.Equal(((string?)null, (string?)null), (vm.MotifErreur, vm.NotesErreur));
        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal((TroisiemeA.Id, "Erreur d'orientation"), Assert.Single(service.Changements));
        Assert.Equal("Awa Kader est maintenant en 3e A. Reste à payer : 125 000 FCFA.", vm.MessageSucces);
        Assert.True(resultat());
    }

    [Fact]
    public async Task Dans_le_meme_niveau_sans_les_frais_pas_de_reste_a_payer_ni_de_case_et_une_classe_refusee_bloque()
    {
        var (vm, service, resultat) = await OuvrirAsync();

        await ChoisirAsync(vm, QuatriemeC);
        Assert.Equal(Complete, vm.SelectionErreur);
        Assert.False(vm.AUnApercu);
        vm.Motif = "Demande des parents";
        await vm.ConfirmerCommand.ExecuteAsync(null);
        Assert.Empty(service.Changements);

        await ChoisirAsync(vm, QuatriemeB);
        Assert.Null(vm.SelectionErreur);
        Assert.Equal("Même niveau : les frais ne changent pas.", vm.TexteNiveau);
        Assert.False(vm.AUnResteAPayer); // compte sans les frais : jamais un faux « 0 »
        Assert.False(vm.ADesNotesAVerifier); // 2 notes en 4e A : même niveau, elles comptent toutes en 4e B
        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("Awa Kader est maintenant en 4e B.", vm.MessageSucces);
        Assert.True(resultat());
    }

    /// <summary>§225 : vers un autre niveau, le texte nomme les matières que la nouvelle classe n'a pas (avec le nombre de notes quand
    /// il y en a plusieurs) et s'arrête à trois ; si toutes ses matières existent, ni avertissement ni case.</summary>
    [Fact]
    public async Task Le_texte_des_notes_nomme_les_matieres_absentes_et_s_arrete_a_trois()
    {
        async Task<ChangerClasseViewModel> VersTroisiemeAsync(params (string, int)[] perdues)
        {
            var (vm, _, _) = await OuvrirAsync(new FauxChangementClasse { Apercu = _ => VersTroisieme with { NotesNonComptees = perdues } });
            await ChoisirAsync(vm, TroisiemeA);
            return vm;
        }

        var aucune = await VersTroisiemeAsync();
        Assert.Equal((false, string.Empty), (aucune.ADesNotesAVerifier, aucune.TexteNotes));
        Assert.Equal("1 note ne comptera pas à son bulletin en 3e A, qui n'a pas sa matière : Latin.", (await VersTroisiemeAsync(("Latin", 1))).TexteNotes);
        Assert.Equal("3 notes ne compteront pas à son bulletin en 3e A, qui n'a pas leurs matières : Latin (2 notes) et Grec (1 note).",
            (await VersTroisiemeAsync(("Latin", 2), ("Grec", 1))).TexteNotes);
        Assert.Equal("6 notes ne compteront pas à son bulletin en 3e A, qui n'a pas leurs matières : Arts (1 note), Grec (1 note), Latin (2 notes) et 2 autres matières.",
            (await VersTroisiemeAsync(("Arts", 1), ("Grec", 1), ("Latin", 2), ("Musique", 1), ("Technologie", 1))).TexteNotes);
    }

    [Fact]
    public async Task Un_echec_reste_dans_la_modale_avec_un_message_clair()
    {
        var service = new FauxChangementClasse { EchecChangement = new DomainException("L'année 2026-2027 est clôturée : rien n'y est modifié.") };
        var (vm, _, resultat) = await OuvrirAsync(service);
        await ChoisirAsync(vm, QuatriemeB);
        vm.Motif = "Demande des parents";

        await vm.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal("L'année 2026-2027 est clôturée : rien n'y est modifié.", vm.MessageErreur);

        service.EchecChangement = new InvalidOperationException("SQLITE_BUSY");
        await vm.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal("Le changement de classe n'a pas été enregistré : rien n'a été modifié. Réessayez.", vm.MessageErreur);
        Assert.Null(resultat());
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public async Task Sans_autre_classe_un_message_remplace_la_liste()
    {
        var (vm, _, _) = await OuvrirAsync(new FauxChangementClasse { Classes = [] });

        Assert.Equal("Aucune autre classe n'existe cette année : créez-la d'abord dans Classes.", vm.MessageClasses);
    }

    [Fact]
    public async Task La_fiche_ouvre_la_modale_puis_relit_la_classe_et_annonce_le_resultat()
    {
        try
        {
            var (fiche, service, _, _) = await FicheEleveFabrique.CreerAsync(
                s => s.Scolarite = new ScolariteEleve(Guid.NewGuid(), "4e A", "2026-2027", new DateTime(2026, 9, 1), []),
                permissions: [.. FicheEleveFabrique.PermissionsConsultation, CodesPermission.InscriptionChangerClasse]);
            var faux = new FauxChangementClasse
            {
                ApresChangement = () => service.Scolarite = new ScolariteEleve(Guid.NewGuid(), "3e A", "2026-2027", new DateTime(2026, 9, 1), []),
            };
            fiche.ServiceChangementClasse = faux;
            Assert.True(fiche.PeutChangerClasse);

            var commande = fiche.ChangerClasseCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ChangerClasseViewModel>(ServiceModal.Instance.ModalActif);
            await modale.Chargement;
            await ChoisirAsync(modale, TroisiemeA);
            modale.Motif = "Erreur d'orientation";
            modale.NotesComprises = true;
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await commande;

            Assert.Equal("Awa Kader est maintenant en 3e A. Reste à payer : 125 000 FCFA.", fiche.MessageConfirmation);
            Assert.Equal("3e A", fiche.ClasseAffichee);
            Assert.Null(ServiceModal.Instance.ModalActif);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Sans_le_droit_le_bouton_est_cache_et_la_commande_refuse()
    {
        try
        {
            var (fiche, _, _, _) = await FicheEleveFabrique.CreerAsync(
                s => s.Scolarite = new ScolariteEleve(Guid.NewGuid(), "4e A", "2026-2027", new DateTime(2026, 9, 1), []));

            Assert.False(fiche.PeutChangerClasse);
            await fiche.ChangerClasseCommand.ExecuteAsync(null);

            Assert.Equal("Vous n'avez pas le droit de changer un élève de classe. Demandez à un administrateur de le faire.", fiche.MessageEchec);
            Assert.Null(ServiceModal.Instance.ModalActif);
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    /// <summary>Le bouton « Changer de classe » de la carte « Parcours de scolarité » reste visible et dans sa carte de 1500 à 700 px.
    /// Captures dans CAPTURES_ELEVE si posée.</summary>
    [AvaloniaTheory]
    [InlineData(1500)]
    [InlineData(1280)]
    [InlineData(1100)]
    [InlineData(700)]
    public async Task Le_bouton_de_la_fiche_tient_a_chaque_largeur(double largeur)
    {
        try
        {
            var (fiche, _, _, _) = await FicheEleveFabrique.CreerAsync(
                s => s.Scolarite = new ScolariteEleve(Guid.NewGuid(), "4e A", "2026-2027", new DateTime(2026, 9, 1), []),
                permissions: [.. FicheEleveFabrique.PermissionsConsultation, CodesPermission.InscriptionChangerClasse]);
            var vue = new GenieSoft.Client.Views.Eleves.ElevesFicheView { DataContext = fiche };
            var fenetre = new Window { Width = largeur, Height = 1400, Content = vue };
            fenetre.Show();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var image = fenetre.CaptureRenderedFrame();

            var bouton = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, fiche.ChangerClasseCommand));
            Assert.True(bouton.IsEffectivelyVisible && bouton.IsEffectivelyEnabled);
            var carte = bouton.GetVisualAncestors().OfType<Border>().First(b => b.Classes.Contains("card"));
            var droiteBouton = bouton.TranslatePoint(new Point(bouton.Bounds.Width, 0), fenetre)!.Value.X;
            var droiteCarte = carte.TranslatePoint(new Point(carte.Bounds.Width, 0), fenetre)!.Value.X;
            Assert.True(droiteBouton <= droiteCarte + 0.5, $"Le bouton sort de sa carte à {largeur} px ({droiteBouton:0} > {droiteCarte:0}).");

            var dossier = Environment.GetEnvironmentVariable("CAPTURES_ELEVE");
            if (!string.IsNullOrEmpty(dossier))
            {
                Directory.CreateDirectory(dossier);
                image!.Save(Path.Combine(dossier, $"fiche-changer-classe-{largeur:0}.png"));
            }
            fenetre.Close();
        }
        finally { FicheEleveFabrique.Nettoyer(); }
    }

    /// <summary>La modale tient de 1500 à 700 px dans chaque état : aperçu complet (noms longs à 700), erreurs de saisie, échec, aucune classe.
    /// Captures dans CAPTURES_ELEVE si posée.</summary>
    [AvaloniaTheory]
    [InlineData(1500, "apercu")]
    [InlineData(1280, "apercu")]
    [InlineData(1100, "apercu")]
    [InlineData(700, "apercu")]
    [InlineData(700, "erreurs")]
    [InlineData(700, "echec")]
    [InlineData(700, "vide")]
    public async Task La_modale_tient_a_chaque_largeur_dans_chaque_etat(double largeur, string etat)
    {
        var longue = new ClassePossible(Guid.NewGuid(), "Terminale D scientifique, groupe du soir (bâtiment B)", 12, null);
        var service = new FauxChangementClasse
        {
            Classes = etat == "vide" ? [] : [QuatriemeB, QuatriemeC, TroisiemeA, longue],
            Apercu = _ => VersTroisieme with
            {
                FraisAAjuster = ["Scolarité : 100 000 FCFA, déjà payé en partie, nouveau tarif 125 000 FCFA", "Cantine du premier trimestre avec supplément : 15 000 FCFA, pas de tarif dans la nouvelle classe"],
                NotesNonComptees = [("Arts plastiques", 1), ("Éducation musicale", 3), ("Grec ancien", 1), ("Latin", 2), ("Technologie", 2)],
            },
        };
        var (vm, _, _) = await OuvrirAsync(service);
        if (etat != "vide") await ChoisirAsync(vm, TroisiemeA);
        if (etat == "erreurs") await vm.ConfirmerCommand.ExecuteAsync(null);
        if (etat == "echec")
        {
            service.EchecChangement = new DomainException("L'année 2026-2027 est clôturée : rien n'y est modifié.");
            vm.Motif = "Erreur d'orientation";
            vm.NotesComprises = true;
            await vm.ConfirmerCommand.ExecuteAsync(null);
        }

        var vue = new ChangerClasseView { DataContext = vm };
        var fenetre = new Window { Width = largeur, Height = 1300, Content = vue };
        fenetre.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var image = fenetre.CaptureRenderedFrame();

        // Sans classe possible, seul « Annuler » reste : ni motif à saisir ni bouton qui ne mène à rien.
        var confirmer = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.ConfirmerCommand));
        Assert.Equal(etat != "vide", confirmer.IsEffectivelyVisible);
        var bouton = etat == "vide" ? vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.AnnulerCommand)) : confirmer;
        Assert.True(bouton.IsEffectivelyVisible && bouton.IsEffectivelyEnabled);
        var droite = bouton.TranslatePoint(new Point(bouton.Bounds.Width, 0), fenetre)!.Value.X;
        Assert.True(droite <= largeur + 0.5, $"Le bouton déborde à {largeur} px ({droite:0} > {largeur}).");
        var attendu = etat switch
        {
            "erreurs" => vm.MotifErreur,
            "echec" => vm.MessageErreur,
            "vide" => vm.MessageClasses,
            _ => vm.TexteResteAPayer,
        };
        Assert.Contains(vue.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == attendu && t.IsEffectivelyVisible);

        var dossier = Environment.GetEnvironmentVariable("CAPTURES_ELEVE");
        if (!string.IsNullOrEmpty(dossier))
        {
            Directory.CreateDirectory(dossier);
            image!.Save(Path.Combine(dossier, $"changer-classe-{largeur:0}-{etat}.png"));
        }
        fenetre.Close();
    }
}
