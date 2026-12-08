using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels;

/// <summary>Travail 23a : la règle commune des listes dépendantes (matière puis enseignant, année puis classe…). Chaque écran dit
/// seulement quelles options sont compatibles avec le choix du dessus ; le reste est fait ici, de la même façon partout :
/// la liste ne contient que ces options, la valeur choisie est gardée si elle y figure encore, sinon le champ est remis à zéro,
/// et une option unique est choisie d'office. La recherche au clavier de la liste porte donc sur la liste filtrée.</summary>
public static class ListeEnCascade
{
    /// <returns>La nouvelle sélection : <paramref name="actuelle"/> si elle est encore proposée, sinon l'option unique, sinon null.</returns>
    public static T? Remplir<T>(ObservableCollection<T> cible, IEnumerable<T> options, Func<T, bool>? actuelle) where T : class
    {
        cible.Clear();
        foreach (var option in options) cible.Add(option);
        return (actuelle is null ? null : cible.FirstOrDefault(actuelle)) ?? (cible.Count == 1 ? cible[0] : null);
    }

    /// <summary>Année → classe : les classes non archivées de l'année affichée dans la barre latérale, par nom. Sans année connue
    /// (premier lancement, tests) : toutes les classes non archivées.</summary>
    public static IEnumerable<ClasseApiDto> ClassesDeLAnneeAffichee(IEnumerable<ClasseApiDto> classes) =>
        classes.Where(c => !c.EstSupprime && (AnneeActive.Selectionnee is not { } annee || c.AnneeScolaireId == annee.Id))
            .OrderBy(c => c.Nom, StringComparer.CurrentCultureIgnoreCase);

    /// <summary>Le message d'une liste de classes vide, ou null.</summary>
    public static string? MessageAucuneClasse(int nombre) =>
        nombre > 0 ? null
        : AnneeActive.Selectionnee is { } a ? $"Aucune classe n'est ouverte pour {a.Libelle}. Créez-en une dans Classes, ou changez d'année dans la barre latérale."
        : "Aucune classe n'existe encore. Créez-en une dans Classes.";
}
