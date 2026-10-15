using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.JournalAudit;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Une ligne de « Postes de l'établissement » (RAPPORT.md §102, lot 1B) : tout ce que la vue affiche est déjà rédigé ici, la vue ne décide de rien.</summary>
/// <param name="StatutTexte">« Autorisé », « En attente de validation »… ou null quand la copie locale de la licence est incomplète (rien plutôt qu'un statut faux).</param>
/// <param name="CopieTexte">Avertissement quand une copie du poste a été détectée, sinon null.</param>
/// <param name="SynchroTexte">« Synchronisé il y a 2 h · 15/10/2026 14:02 » ou « Jamais synchronisé ».</param>
/// <param name="EstEnRetard">Vrai si la dernière synchronisation date de plus de <see cref="LignePoste.JoursAvantRetard"/> jours.</param>
public sealed record LignePoste(
    Guid Id, string Nom, string TypeTexte, bool EstCePoste,
    string? StatutTexte, VarianteBadgeAudit StatutVariante, string? CopieTexte,
    string SynchroTexte, bool EstEnRetard, string NomAccessible)
{
    /// <summary>Au-delà, un poste « n'a pas synchronisé depuis N jours » : une semaine sans synchronisation, c'est une semaine de données qui n'ont pas rejoint les autres postes.</summary>
    public const int JoursAvantRetard = 7;

    /// <summary>Le délai de grâce d'un poste en attente de validation. Valeur du serveur (<c>LicenceAppareilConstantes.DelaiDeGrace</c>), reprise ici pour l'AFFICHAGE seulement :
    /// c'est le serveur qui décide du blocage.</summary>
    public static readonly TimeSpan DelaiDeGrace = TimeSpan.FromHours(72);

    public bool AStatut => StatutTexte is not null;

    public bool ACopie => CopieTexte is not null;

    public bool StatutEstSucces => StatutVariante == VarianteBadgeAudit.Success;

    public bool StatutEstAvertissement => StatutVariante == VarianteBadgeAudit.Warn;

    public bool StatutEstDanger => StatutVariante == VarianteBadgeAudit.Danger;

    public static LignePoste Depuis(AppareilApiDto poste, DateTime maintenantUtc)
    {
        var (statut, variante) = Statut(poste, maintenantUtc);
        var synchro = poste.DerniereSync is { } derniere
            ? $"Synchronisé {DatesRelatives.Depuis(derniere, maintenantUtc)} · {DatesRelatives.Absolue(derniere)}"
            : "Jamais synchronisé";
        var enRetard = poste.DerniereSync is { } d && maintenantUtc - DateTime.SpecifyKind(d, DateTimeKind.Utc) > TimeSpan.FromDays(JoursAvantRetard);
        var copie = poste.CopieDetectee ? "Une copie de ce poste a été détectée sur une autre machine. Seul le support peut la valider." : null;
        var type = LibelleType(poste.TypeAppareil);

        var accessible = $"{(poste.EstCePoste ? "Ce poste : " : "Poste ")}{poste.NomAppareil}, {type}. {statut ?? "Statut de licence non communiqué"}. {synchro}.";

        return new LignePoste(poste.Id, poste.NomAppareil, type, poste.EstCePoste, statut, variante, copie, synchro, enRetard, accessible);
    }

    private static (string? Texte, VarianteBadgeAudit Variante) Statut(AppareilApiDto poste, DateTime maintenantUtc) => poste.StatutLicence switch
    {
        StatutLicenceAppareil.Autorise => ("Autorisé", VarianteBadgeAudit.Success),
        StatutLicenceAppareil.Refuse => ("Refusé — contactez le support", VarianteBadgeAudit.Danger),
        StatutLicenceAppareil.EnAttente when poste.DateDebutAttente is { } debut => AttenteDe(debut, maintenantUtc),
        _ => (null, VarianteBadgeAudit.Neutral),
    };

    private static (string?, VarianteBadgeAudit) AttenteDe(DateTime debut, DateTime maintenantUtc)
    {
        var limite = DateTime.SpecifyKind(debut, DateTimeKind.Utc) + DelaiDeGrace;
        return maintenantUtc < limite
            ? ($"En attente de validation (jusqu'au {limite.ToLocalTime():dd/MM à HH:mm})", VarianteBadgeAudit.Warn)
            : ("En attente de validation — délai dépassé, contactez le support", VarianteBadgeAudit.Danger);
    }

    private static string LibelleType(string type) => type.Trim().ToLowerInvariant() switch
    {
        "desktop" => "Ordinateur",
        "" => "Poste",
        _ => type.Trim(),
    };
}
