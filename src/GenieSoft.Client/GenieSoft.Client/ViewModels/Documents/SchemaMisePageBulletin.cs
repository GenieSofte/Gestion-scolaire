using System.Text.Json;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Schéma interprété de GabaritBulletin.ConfigurationMisePage (Point 2 de l'audit §6.A,
/// rendu piloté par gabarit) — reproduit en JSON par
/// GenieSoft.Persistence.Commun.Configurations.GabaritBulletinConfiguration (gabarits système
/// seedés "Général (avec rang)"/"Professionnel (sans rang)"), jamais référencé depuis ce projet
/// Client (qui ne connaît que la colonne brute). Les 2 exemples de bulletins réels audités ne
/// différaient, à rendu égal, que par la présence ou non de la moyenne de classe/du rang : les
/// autres différences (mode de calcul de la moyenne finale, split devoir/composition) restent
/// hors périmètre de ce lot — voir PLAN/PROGRESSION.md.</summary>
public sealed record SchemaMisePageBulletin(
    bool AfficherMoyenneClasseParMatiere = true,
    bool AfficherRangParMatiere = true,
    bool AfficherRangGlobal = true)
{
    /// <summary>Schéma par défaut — tout affiché. Comportement du "Gabarit standard" seedé
    /// (ConfigurationMisePage = null) et de tout gabarit dont le JSON est absent ou invalide :
    /// mieux vaut montrer une donnée déjà calculée (dégradation vers l'existant) que la cacher
    /// silencieusement sur une erreur de parsing.</summary>
    public static readonly SchemaMisePageBulletin ParDefaut = new();

    /// <summary>Désérialise ConfigurationMisePage, ou retourne <see cref="ParDefaut"/> si null,
    /// vide ou invalide — jamais d'exception remontée jusqu'à l'écran pour un gabarit mal formé.</summary>
    public static SchemaMisePageBulletin DepuisJson(string? configurationMisePage)
    {
        if (string.IsNullOrWhiteSpace(configurationMisePage))
            return ParDefaut;

        try
        {
            return JsonSerializer.Deserialize<SchemaMisePageBulletin>(configurationMisePage) ?? ParDefaut;
        }
        catch (JsonException)
        {
            return ParDefaut;
        }
    }
}
