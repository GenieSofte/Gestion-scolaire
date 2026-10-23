using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Libellés français de ce qui décide de la place d'une note sur le bulletin (RAPPORT.md §119) : la catégorie d'un type
/// d'évaluation et la nature d'une matière. Les listes servent aux menus déroulants : l'indice d'un choix est celui de sa valeur
/// dans <see cref="Categories"/> / <see cref="Natures"/>.</summary>
public static class LibellesBulletin
{
    /// <summary>Dans l'ordre du menu : « À préciser » (Autre) en dernier, pour qu'on ne le choisisse pas par défaut.</summary>
    public static CategorieEvaluation[] Categories { get; } =
    [
        CategorieEvaluation.Devoir,
        CategorieEvaluation.Interrogation,
        CategorieEvaluation.Composition,
        CategorieEvaluation.Examen,
        CategorieEvaluation.Pratique,
        CategorieEvaluation.Autre,
    ];

    public static NatureMatiere[] Natures { get; } =
    [
        NatureMatiere.Normale,
        NatureMatiere.Eps,
        NatureMatiere.Conduite,
        NatureMatiere.Facultative,
    ];

    public static IReadOnlyList<string> LibellesCategories { get; } = Categories.Select(Categorie).ToList();

    public static IReadOnlyList<string> LibellesNatures { get; } = Natures.Select(Nature).ToList();

    public static string Categorie(CategorieEvaluation categorie) => categorie switch
    {
        CategorieEvaluation.Devoir => "Devoir",
        CategorieEvaluation.Interrogation => "Interrogation",
        CategorieEvaluation.Composition => "Composition",
        CategorieEvaluation.Examen => "Examen",
        CategorieEvaluation.Pratique => "Travaux pratiques",
        _ => "À préciser",
    };

    public static string Nature(NatureMatiere nature) => nature switch
    {
        NatureMatiere.Eps => "EPS",
        NatureMatiere.Conduite => "Conduite (notée directement)",
        NatureMatiere.Facultative => "Facultative (sans note, elle ne compte pas)",
        _ => "Matière ordinaire",
    };

    public static int IndiceCategorie(CategorieEvaluation categorie) => Math.Max(0, Array.IndexOf(Categories, categorie));

    public static CategorieEvaluation CategorieA(int indice) => indice >= 0 && indice < Categories.Length ? Categories[indice] : CategorieEvaluation.Autre;

    public static int IndiceNature(NatureMatiere nature) => Math.Max(0, Array.IndexOf(Natures, nature));

    public static NatureMatiere NatureA(int indice) => indice >= 0 && indice < Natures.Length ? Natures[indice] : NatureMatiere.Normale;
}
