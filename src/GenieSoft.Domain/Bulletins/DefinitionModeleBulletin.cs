using System.Text.Json;
using System.Text.Json.Serialization;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Bulletins;

/// <summary>Moyenne d'une composante : pondérée par le coefficient de chaque évaluation, ou moyenne simple des notes.</summary>
public enum ModeMoyenneComposante
{
    Ponderee = 0,
    Simple = 1,
}

/// <summary>Composante sans aucune note pour un élève (ex. EPS sans composition) : ignorée (son poids se répartit sur les
/// autres), ou comptée 0.</summary>
public enum RegleComposanteAbsente
{
    Ignoree = 0,
    CompteZero = 1,
}

/// <summary>Matière sans aucune note pour un élève : « NC », coefficient retiré du total ; ou comptée 0, coefficient gardé
/// (bulletin 2 : EPS « NC », 0 point, coefficient 1 dans le total de 26).</summary>
public enum RegleMatiereSansNote
{
    NonClasse = 0,
    CompteZero = 1,
}

/// <summary>Moyenne annuelle : aucune ; moyenne des périodes ; moyenne pondérée des périodes ; calculée sur toutes les
/// notes de l'année (l'appelant passe alors au moteur les évaluations de toute l'année).</summary>
public enum ModeMoyenneAnnuelle
{
    Aucune = 0,
    MoyennePeriodes = 1,
    Ponderee = 2,
    ToutesNotes = 3,
}

/// <summary>Une composante d'une matière (« Notes de classe », « Composition ») : les catégories d'évaluation qui la
/// forment et son poids dans la moyenne de la matière.</summary>
public sealed record DefinitionComposante(string Code, string Libelle, IReadOnlyList<CategorieEvaluation> Categories, decimal Poids);

/// <summary>Distinction proposée à partir d'un seuil de moyenne, avec une note de conduite minimale facultative.</summary>
public sealed record DefinitionDistinction(string Libelle, decimal Seuil, decimal? ConduiteMinimale = null);

/// <summary>Un libellé atteint à partir d'un seuil (échelle des appréciations suggérées : « Passable » dès 10…).</summary>
public sealed record SeuilLibelle(decimal Seuil, string Libelle);

/// <summary>« Comment on calcule » (RAPPORT.md §114.6.1, point 2).</summary>
public sealed record ReglesCalculBulletin(
    IReadOnlyList<DefinitionComposante> Composantes,
    ModeMoyenneComposante MoyenneComposante,
    RegleComposanteAbsente ComposanteAbsente,
    RegleMatiereSansNote MatiereSansNote,
    bool RangGeneral,
    bool RangParMatiere,
    ModeMoyenneAnnuelle MoyenneAnnuelle,
    IReadOnlyList<decimal> PoidsPeriodes,
    IReadOnlyList<DefinitionDistinction> Distinctions,
    decimal? SeuilDecision,
    string LibelleDecisionFavorable,
    string LibelleDecisionDefavorable,
    IReadOnlyList<string> AutresDecisions);

/// <summary>La page A4 du bulletin : une mise en page par maquette (PLAN/Bulletin/maquettes). Les valeurs sont enregistrées dans le
/// JSON du modèle par leur nom : ne jamais les renommer.</summary>
public enum DispositionBulletin
{
    /// <summary>Maquette « Collège / lycée » : notes de classe et composition, rang, appréciation et visa par discipline.</summary>
    CollegeLycee = 0,

    /// <summary>Maquette « Formation professionnelle » : une moyenne par matière, les points, la moyenne semestrielle et annuelle
    /// détaillées, appréciations en cases à cocher et observation libre.</summary>
    Professionnelle = 1,
}

/// <summary>« Comment on présente » (RAPPORT.md §114.6.1, point 3) : ce que le document imprimé lit du modèle.</summary>
public sealed record PresentationBulletin(
    string Titre,
    IReadOnlyList<string> LignesEntete,
    bool NotesMultipliees,
    bool ColonnePoints,
    bool AppreciationParMatiere,
    IReadOnlyList<SeuilLibelle> EchelleAppreciation,
    bool ColonneVisa,
    IReadOnlyList<string> ChoixConduite,
    IReadOnlyList<string> ChoixTravail,
    bool AppreciationGenerale,
    DispositionBulletin Disposition = DispositionBulletin.CollegeLycee);

/// <summary>Définition typée d'un modèle de bulletin (RAPPORT.md §114.6.1) : ce qu'on évalue et comment on calcule, puis
/// comment on présente. Enregistrée en JSON versionné dans <c>gabarit_bulletin</c> ; plus aucun HTML.</summary>
public sealed record DefinitionModeleBulletin(int VersionSchema, ReglesCalculBulletin Calcul, PresentationBulletin Presentation)
{
    /// <summary>Version du schéma JSON produite par ce code. Un modèle d'une version plus récente est refusé à la lecture.</summary>
    public const int VersionSchemaCourante = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = false,
    };

    public string Serialiser() => JsonSerializer.Serialize(this, Options);

    /// <summary>Lit une définition enregistrée ; null si le texte est vide, illisible, ou d'un schéma plus récent que ce poste.</summary>
    public static DefinitionModeleBulletin? Lire(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            var definition = JsonSerializer.Deserialize<DefinitionModeleBulletin>(json, Options);
            return definition is { Calcul: not null, Presentation: not null } && definition.VersionSchema is >= 1 and <= VersionSchemaCourante
                ? definition
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
