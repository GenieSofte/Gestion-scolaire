using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.GuideCaptures;

/// <summary>Les captures du guide, chapitre par chapitre. Les numéros correspondent aux légendes de Aide/guide-utilisation.md.</summary>
public static class Scenarios
{
    public static IReadOnlyList<Capture> Tous { get; } =
    [
        new("eleves-liste", "Élèves",
        [
            (1, "texte:Élèves#1"), (2, "champ:Rechercher un élève, un matricule…"), (3, "texte:Tous+texte:Inactifs"),
            (4, "texte:205 sur 205"), (5, "texte:Abdoul Kader Baaré"), (6, "texte:Inscrire un élève"), (7, "texte:Nouvel élève"),
        ], ZoomsDemandes: [("filtres", [2, 3, 4])]),
        new("eleves-volet", "Élèves",
        [
            (1, "libelle:Abdoulaye Abdou#1"), (2, "texte:Classe+texte:Situation financière+texte:En retard"), (3, "texte:Ouvrir la fiche complète"),
            (4, "texte:Archiver ce dossier"),
        ], [LigneExemple]),
        new("eleves-nouveau", "Nouvel élève",
        [
            (1, "texte:Choisir une photo"), (2, "champ:ex. Rahila+champ:ex. Abdou"), (3, "debut:Attribué automatiquement"),
            (4, "texte:Facultatif — sélectionner…"), (5, "carte:Tuteur principal"), (6, "debut:4 champs obligatoires"),
            (7, "texte:Inscrire l'élève"),
        ]),
        new("eleves-nouveau-rempli", "Nouvel élève",
        [
            (1, "champ:ex. Rahila+champ:ex. Abdou"), (2, "champ:ex. Niamey"), (3, "texte:Inscrire l'élève"),
        ], [RemplirNouvelEleve]),
        new("eleves-fiche", "Élèves",
        [
            (1, "texte:Vue d'ensemble+texte:Documents#2"), (2, "texte:Modifier"), (3, "carte:Informations personnelles"),
            (4, "carte:Tuteurs et contacts"), (5, "carte:Statut du dossier"), (6, "carte:Alertes"), (7, "carte:Parcours de scolarité"),
        ], [LigneExemple, OuvrirFiche]),
        new("enseignants-liste", "Enseignants",
        [
            (1, "texte:Enseignants#1"), (2, "champ:Rechercher un enseignant, un code, une spécialité…"), (3, "texte:Tous+texte:Inactifs"),
            (4, "texte:32 sur 32"), (5, "texte:Abdoulaye Boubacar"), (6, "texte:Nouvel enseignant"),
        ]),
        new("enseignants-nouveau", "Nouvel enseignant",
        [
            (1, "champ:ex. Moussa+champ:ex. Illiassou"), (2, "champ:ex. ENS-001"),
            (3, "texte:Éducation civique+texte:Hausa+texte:Techniques de vente"), (4, "texte:Annuler+texte:Ajouter l'enseignant"),
        ]),
        new("enseignants-fiche", "Enseignants",
        [
            (1, "texte:Vue d'ensemble+texte:Documents#2"), (2, "texte:Modifier"), (3, "texte:Archiver"), (4, "carte:Identité et contact"),
            (5, "carte:Matières enseignées"), (6, "carte:Statut du dossier"), (7, "carte:Alertes"),
        ], [OuvrirFicheEnseignant]),
        new("classes-liste", "Classes",
        [
            (1, "texte:Classes#1"), (2, "champ:Rechercher une classe, un professeur…"), (3, "texte:Toutes+texte:Archivées"),
            (4, "carte:CE2 A"), (5, "texte:Voir la classe#1"), (6, "texte:Dupliquer 2026-2027"), (7, "texte:Nouvelle classe"),
        ]),
        new("classes-fiche", "Classes",
        [
            (1, "texte:Modifier"), (2, "carte:Informations générales"), (3, "carte:Matières et enseignants"),
            (4, "carte:Présence aujourd'hui"), (5, "carte:Emploi du temps#2"), (6, "carte:Alertes"),
        ], [OuvrirFicheClasse]),
        new("notes-saisie", "Notes & bulletins",
        [
            (1, "carte:Période"), (2, "texte:Devoir 2"), (3, "texte:Ajouter une évaluation"), (4, "champ:Rechercher un élève (nom ou matricule)+debut:Entrée ou"),
            (5, "libelle:Absent · compte 0"), (6, "texte:Notes+texte:Vue d'ensemble"), (7, "texte:Verrouiller…"),
        ], [ChoisirClasseNotes]),
        new("notes-bulletins", "Notes & bulletins",
        [
            (1, "texte:Avancement de la période"), (2, "texte:Saisie#1+texte:Publiés#1"), (3, "debut:✓ tout est verrouillé"),
            (4, "libelle:Partiellement publiés#1"), (5, "texte:Voir#1"), (6, "nom:MenuLigneBulletins#1"),
        ], [OngletBulletins]),
        new("presences-appel", "Présences",
        [
            (1, "texte:Faire l'appel"), (2, "carte:Classe"), (3, "libelle:Rahila Amadou"), (4, "texte:Présent#1+texte:Retard#1"),
        ]),
        new("presences-registre", "Présences",
        [
            (1, "texte:Registre des absences"), (2, "champ:Rechercher un élève, une classe…"),
            (3, "texte:Réinitialiser les filtres"), (4, "libelle:Absence#1+libelle:Non justifiée#1"),
        ], [OngletRegistre]),
        new("finances-liste", "Finances",
        [
            (1, "carte:Paiements en retard+carte:Dépenses"), (2, "texte:Paiements#1+texte:Salaires"), (3, "champ:Rechercher un élève, une classe…"),
            (4, "texte:Tous+texte:Impayé"), (5, "libelle:Abdoulaye Abdou#1"), (6, "texte:Ajouter un frais facultatif"),
        ]),
        new("finances-encaissements", "Finances", [(1, "texte:Encaissements#1")], [OngletEncaissementsAnnee]),
        new("finances-depenses", "Finances", [(1, "texte:Dépenses#1")], [c => OngletFinances(c, GenieSoft.Client.ViewModels.Finances.OngletFinances.Depenses)]),
        new("finances-salaires", "Finances", [(1, "texte:Salaires#1")], [c => OngletFinances(c, GenieSoft.Client.ViewModels.Finances.OngletFinances.Salaires)]),
        new("documents-liste", "Documents",
        [
            (1, "champ:Rechercher un document, un élève…"), (2, "texte:Tous les types"), (3, "texte:565 sur 565"),
            (4, "libelle:Bulletin 1er trimestre 2026-2027#1"), (5, "texte:Générer un document"),
        ]),
        new("parametres-identite", "Paramètres",
        [
            (1, "texte:Identité+texte:Apparence"), (2, "texte:Choisir un logo"), (3, "carte:Informations générales"),
        ]),
        new("parametres-academique", "Paramètres",
        [
            (1, "texte:Académique"), (2, "texte:Années scolaires+texte:Statuts des enseignants"), (3, "libelle:Vos années"),
        ], [OngletAcademique]),
        new("parametres-academique-regles", "Paramètres",
        [
            (1, "texte:Règles"), (2, "carte:Passage en classe supérieure"), (3, "carte:Conduite"), (4, "texte:Numérotation des matricules"),
        ], [c => Parametres(c, "academique", "regles")]),
        new("parametres-academique-niveaux", "Paramètres",
        [
            (1, "texte:Niveaux et filières#1"), (2, "texte:Jardin d'enfants+texte:1 niveau"), (3, "texte:3ème+texte:6ème"), (4, "texte:Lycée"),
        ], [c => Parametres(c, "academique", "niveaux")]),
        new("parametres-academique-evaluations", "Paramètres",
        [
            (1, "texte:Types d'évaluation#1"), (2, "texte:Composition+texte:Travaux pratiques"), (3, "texte:Ajouter un type d'évaluation"), (4, "champ:ex. Travaux pratiques+champ:ex. TP"),
        ], [c => Parametres(c, "academique", "evaluations")]),
        new("parametres-academique-bulletins", "Paramètres",
        [
            (1, "texte:Bulletins#1"), (2, "texte:Collège / lycée — composition et rang+debut:Moyenne de matière : "), (3, "texte:· modèle par défaut"), (4, "texte:Modèle de chaque niveau"),
        ], [c => Parametres(c, "academique", "bulletins")]),
        new("parametres-academique-statuts-eleves", "Paramètres",
        [
            (1, "texte:Statuts des élèves#1"), (2, "texte:Actif+texte:Dans les effectifs"), (3, "champ:ex. Transféré"), (4, "libelle:Hors effectifs#5+libelle:Dans les effectifs#2")
        ], [c => Parametres(c, "academique", "statuts-eleves")]),
        new("parametres-academique-statuts-enseignants", "Paramètres",
        [
            (1, "texte:Statuts des enseignants#1"), (2, "texte:Actif+texte:Retraité"), (3, "champ:ex. Vacataire"), (4, "texte:Ajouter le statut"),
        ], [c => Parametres(c, "academique", "statuts-enseignants")]),
        new("parametres-frais-tarifs", "Paramètres",
        [
            (1, "texte:Tarifs#1+texte:Rythmes de paiement"), (2, "texte:1er trimestre+texte:Année complète"), (3, "texte:Général+texte:Professionnel"), (4, "debut:46 cases sans tarif"), (5, "libelle:Grande section"), (6, "texte:Appliquer à tous#2"), (7, "texte:Copier…#1"),
        ], [c => Parametres(c, "frais", "tarifs")]),
        new("parametres-frais-types", "Paramètres",
        [
            (1, "texte:Types de frais#1"), (2, "texte:Cantine+texte:Frais d'inscription"), (3, "champ:ex. Scolarité"), (4, "texte:Ajouter un type de frais"),
        ], [c => Parametres(c, "frais", "types")]),
        new("parametres-frais-rythmes", "Paramètres",
        [
            (1, "texte:Rythmes de paiement#1"), (2, "texte:1er trimestre+texte:Année complète"), (3, "champ:ex. Trimestre 1"), (4, "texte:Ajouter la période"),
        ], [c => Parametres(c, "frais", "periodes")]),
        new("parametres-securite", "Paramètres",
        [
            (1, "texte:Compte et sécurité"), (2, "texte:Identifiant+texte:Dernière connexion"), (3, "texte:Conditions d'utilisation+texte:Politique de confidentialité"), (4, "texte:Se déconnecter"), (5, "libelle:Mot de passe#1"),
        ], [c => Parametres(c, "securite", null)]),
        new("parametres-securite-suite", "Paramètres",
        [
            (1, "libelle:Postes de l'établissement"), (2, "debut:Synchronisé "),
            (3, "debut:Pas de synchronisation depuis plus d'une semaine#1"),
        ], [c => Parametres(c, "securite", null), c => Defiler(c, "Postes de l'établissement")]),
        new("parametres-securite-journal", "Paramètres",
        [
            (1, "libelle:Journal d'audit"), (2, "libelle:Échec de connexion"), (3, "texte:Voir tout le journal"),
        ], [c => Parametres(c, "securite", null), c => Defiler(c, "Journal d'audit")]),
    ];

    /// <summary>Sélectionne l'élève d'exemple (3e ligne, dossier de démonstration complet) : ouvre le volet de consultation.</summary>
    private static Task LigneExemple(ContexteCapture c)
    {
        c.Fenetre.GetVisualDescendants().OfType<ListBox>().First(l => l.Name == "ListeEleves").SelectedIndex = 2;
        return Task.CompletedTask;
    }

    /// <summary>Étape 2 du pas-à-pas : l'identité saisie, comme le ferait le secrétariat.</summary>
    private static Task RemplirNouvelEleve(ContexteCapture c)
    {
        Champ(c, "ex. Rahila").Text = "Mariama";
        Champ(c, "ex. Abdou").Text = "Souley";
        Champ(c, "ex. Niamey").Text = "Maradi";
        return Task.CompletedTask;
    }

    private static TextBox Champ(ContexteCapture c, string texteAide) =>
        c.Fenetre.GetVisualDescendants().OfType<TextBox>().First(t => t.PlaceholderText == texteAide && t.IsEffectivelyVisible);

    private static Task OuvrirFiche(ContexteCapture c)
    {
        Vue<ElevesListeViewModel>(c).OuvrirFicheCompleteCommand.Execute(null);
        return Task.CompletedTask;
    }


    private static Task OuvrirFicheEnseignant(ContexteCapture c)
    {
        GenieSoft.Client.Services.ContexteFicheEnseignant.Prochain = Vue<GenieSoft.Client.ViewModels.Enseignants.EnseignantsListeViewModel>(c).LignesAffichees[0];
        c.Vm.EcranSelectionne = c.Vm.Ecrans.First(e => e.Nom == "Fiche enseignant");
        return Task.CompletedTask;
    }

    private static Task OuvrirFicheClasse(ContexteCapture c)
    {
        GenieSoft.Client.Services.ContexteFicheClasse.Prochain = Vue<GenieSoft.Client.ViewModels.Classes.ClassesListeViewModel>(c).ClassesCollege[1];
        c.Vm.EcranSelectionne = c.Vm.Ecrans.First(e => e.Nom == "Fiche classe");
        return Task.CompletedTask;
    }

    /// <summary>3ème A, première matière qui a des évaluations : la grille de saisie remplie.</summary>
    private static async Task ChoisirClasseNotes(ContexteCapture c)
    {
        var vm = Vue<GenieSoft.Client.ViewModels.Notes.NotesViewModel>(c);
        await vm.Initialisation;
        vm.ClasseSelectionnee = vm.ClassesDisponibles.First(x => x.Libelle.StartsWith("3ème A"));
        await vm.ChargementContexte;
        foreach (var m in vm.MatieresDisponibles.ToList())
        {
            vm.MatiereSelectionnee = m;
            await vm.ChargementContexte;
            if (vm.Lignes.Count > 0 && vm.Evaluations.Count > 0) return;
        }
    }

    private static Task OngletBulletins(ContexteCapture c)
    {
        Vue<GenieSoft.Client.ViewModels.Notes.NotesViewModel>(c).OngletActif = 1;
        return Task.CompletedTask;
    }

    private static Task OngletRegistre(ContexteCapture c)
    {
        c.Fenetre.GetVisualDescendants().OfType<TabControl>().First().SelectedIndex = 1;
        return Task.CompletedTask;
    }


    private static Task OngletAcademique(ContexteCapture c)
    {
        Vue<GenieSoft.Client.ViewModels.Parametres.ParametresViewModel>(c).SelectionnerOngletCommand.Execute("academique");
        return Task.CompletedTask;
    }

    /// <summary>Ouvre un onglet de Paramètres et, s'il en a, une de ses sections (Académique, Frais de scolarité).</summary>
    private static Task Parametres(ContexteCapture c, string onglet, string? section)
    {
        var vm = Vue<GenieSoft.Client.ViewModels.Parametres.ParametresViewModel>(c);
        vm.SelectionnerOngletCommand.Execute(onglet);
        if (section is not null)
            (onglet == "frais" ? vm.Frais.SelectionnerSectionCommand : vm.Academique.SelectionnerSectionCommand).Execute(section);
        return Task.CompletedTask;
    }

    /// <summary>Fait défiler la page jusqu'au titre donné (bas d'un écran long).</summary>
    private static Task Defiler(ContexteCapture c, string titre)
    {
        var bloc = c.Fenetre.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == titre && t.IsEffectivelyVisible);
        var defilement = bloc.GetVisualAncestors().OfType<ScrollViewer>().First();
        // Le titre en haut de la vue, pas seulement « visible » en bas comme le ferait BringIntoView.
        if (bloc.TranslatePoint(default, (Avalonia.Visual)defilement.Content!) is { } p)
            defilement.Offset = new Avalonia.Vector(0, Math.Max(0, p.Y - 24));
        return Task.CompletedTask;
    }

    private static async Task OngletFinances(ContexteCapture c, GenieSoft.Client.ViewModels.Finances.OngletFinances onglet)
    {
        Vue<GenieSoft.Client.ViewModels.Finances.FinancesViewModel>(c).OngletActif = onglet;
        await Task.Delay(300);
    }

    private static async Task OngletEncaissementsAnnee(ContexteCapture c)
    {
        Vue<GenieSoft.Client.ViewModels.Finances.FinancesViewModel>(c).PeriodeEncaissementsIndex = (int)GenieSoft.Client.ViewModels.Finances.PeriodeEncaissements.Annee;
        await OngletFinances(c, GenieSoft.Client.ViewModels.Finances.OngletFinances.Encaissements);
    }

    private static T Vue<T>(ContexteCapture c) =>
        c.Fenetre.GetVisualDescendants().OfType<Control>().Select(x => x.DataContext).OfType<T>().First();
}
