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
            (5, "libelle:Absent · compte 0"), (6, "texte:Notes+texte:Vue d'ensemble"), (7, "texte:Enregistrer+texte:Verrouiller…"),
        ], [ChoisirClasseNotes]),
        new("notes-bulletins", "Notes & bulletins",
        [
            (1, "texte:Bulletins"), (2, "carte:Période"), (3, "libelle:Partiellement publiés#1"), (4, "texte:Conseil de classe#1"),
            (5, "texte:Voir#1+texte:Exporter#1"), (6, "texte:Régénérer#1"), (7, "texte:Générer"),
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
            (1, "carte:Paiements en retard+carte:Dépenses"), (2, "texte:Paiements+texte:Salaires"), (3, "champ:Rechercher un élève, une classe…"),
            (4, "texte:Tous+texte:Impayé"), (5, "libelle:Abdoulaye Abdou+libelle:15 000 / 141 000 FCFA"), (6, "texte:Assigner des frais"),
        ]),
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

    private static T Vue<T>(ContexteCapture c) =>
        c.Fenetre.GetVisualDescendants().OfType<Control>().Select(x => x.DataContext).OfType<T>().First();
}
