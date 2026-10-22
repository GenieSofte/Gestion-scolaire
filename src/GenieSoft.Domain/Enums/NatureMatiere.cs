namespace GenieSoft.Domain.Enums;

/// <summary>Rôle d'une matière dans le calcul du bulletin (RAPPORT.md §114.6.10). Les valeurs sont enregistrées en nombre :
/// ne jamais les renuméroter.</summary>
public enum NatureMatiere
{
    /// <summary>Matière ordinaire : sa moyenne vient des composantes du modèle.</summary>
    Normale = 0,

    /// <summary>Conduite : notée directement (toutes ses notes forment une seule moyenne, sans composantes).</summary>
    Conduite = 1,

    /// <summary>Éducation physique et sportive : calculée comme une matière ordinaire, repérée pour l'affichage.</summary>
    Eps = 2,

    /// <summary>Matière facultative : sans aucune note, elle ne compte jamais (ni NC à 0, ni coefficient).</summary>
    Facultative = 3,
}
