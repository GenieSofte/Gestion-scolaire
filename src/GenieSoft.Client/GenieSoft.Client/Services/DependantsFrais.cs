using System.Collections.Generic;

namespace GenieSoft.Client.Services;

/// <summary>Ce qui dépend d'un type de frais ou d'une période de frais (RAPPORT.md §100, Phase 1) : les tarifs encore actifs et les échéanciers déjà
/// créés pour les élèves. Contrairement aux années ou aux niveaux (<see cref="DependantsArchivage"/>), un usage n'INTERDIT pas l'archivage : un type
/// de frais utilisé reste archivable, il disparaît des listes mais reste dans l'historique des échéanciers. Cette information sert à choisir le bon
/// mot (« Supprimer » pour ce qui n'a jamais servi, « Archiver » sinon) et à dire exactement ce que l'action touche.</summary>
public sealed record DependantsFrais(int Tarifs, int Echeanciers)
{
    public static DependantsFrais Aucun { get; } = new(0, 0);

    /// <summary>Vrai si rien ne s'y rattache : le retirer ne laisse aucune trace dans les données de l'école.</summary>
    public bool EstInutilise => Tarifs == 0 && Echeanciers == 0;

    /// <summary>« 12 tarifs et 340 échéanciers », « 3 tarifs », « 1 échéancier » ; vide si inutilisé.</summary>
    public string Enumeration()
    {
        var morceaux = new List<string>();
        if (Tarifs > 0)
        {
            morceaux.Add($"{Tarifs} {(Tarifs > 1 ? "tarifs" : "tarif")}");
        }

        if (Echeanciers > 0)
        {
            morceaux.Add($"{Echeanciers} {(Echeanciers > 1 ? "échéanciers" : "échéancier")}");
        }

        return string.Join(" et ", morceaux);
    }

    /// <summary>Texte court d'une ligne de liste : « Jamais utilisé » ou l'énumération.</summary>
    public string UsageCourt => EstInutilise ? "Jamais utilisé" : Enumeration();
}
