namespace GenieSoft.Domain.Enums;

/// <summary>Famille d'un type d'évaluation (RAPPORT.md §114.6.2) : c'est elle, et non le code libre du type, qui rattache
/// une évaluation à une composante du modèle de bulletin (« Notes de classe » = devoirs et interrogations ; « Composition »).
/// Les valeurs sont enregistrées en nombre : ne jamais les renuméroter.</summary>
public enum CategorieEvaluation
{
    Autre = 0,
    Devoir = 1,
    Interrogation = 2,
    Composition = 3,
    Examen = 4,
    Pratique = 5,
}
