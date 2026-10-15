using System;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.JournalAudit;

/// <summary>Variante visuelle d'un badge (badge--success/info/neutral/warn/danger) — les 5 variantes que Badge.cs prend en charge. Choisie par <see cref="LibellesAudit"/>
/// selon la NATURE de l'action (RAPPORT.md §102, lot 1C) : jusqu'ici toutes les lignes du journal portaient la même variante neutre. Sert aussi au statut d'un poste.</summary>
public enum VarianteBadgeAudit
{
    Success,
    Info,
    Neutral,
    Warn,
    Danger,
}

/// <summary>
/// Une ligne du journal d'audit, déjà rédigée pour l'utilisateur (RAPPORT.md §102, lot 1C) : la vue n'affiche que du texte lisible — « Mot de passe changé », « Frais de scolarité »,
/// « Montant : 45 000 FCFA → 50 000 FCFA » — jamais les codes que la base stocke. Simple record (rien n'est modifiable : le journal est strictement en lecture seule, UC-016).
///
/// Cinq booléens calculés (Est*) plutôt qu'une chaîne de classe de style : Classes.success/info/neutral/warn/danger sont posées d'avance dans le DataTemplate, seule leur bascule
/// est liée à <see cref="Variante"/>.
/// </summary>
/// <param name="Horodatage">« Aujourd'hui, 14:32 », « Hier, 15:20 » ou « 13/10/2026 15:20 ».</param>
/// <param name="HorodatageComplet">La date et l'heure exactes, avec les secondes (info-bulle).</param>
/// <param name="Nom">Nom de l'auteur (« Utilisateur inconnu » s'il n'est pas encore arrivé sur ce poste).</param>
/// <param name="Initiales">Initiales affichées dans l'avatar.</param>
/// <param name="Variante">Couleur du badge « Action ».</param>
/// <param name="Action">Libellé de l'action (« Création », « Mot de passe changé »).</param>
/// <param name="Module">Libellé du module (« Frais de scolarité »).</param>
/// <param name="Detail">Le détail : ce qui a changé, de quoi à quoi.</param>
/// <param name="Entite">Libellé de ce qui est concerné (« Tarif », « Compte utilisateur »).</param>
public sealed record EntreeJournalLigne(
    string Horodatage,
    string HorodatageComplet,
    string Nom,
    string Initiales,
    VarianteBadgeAudit Variante,
    string Action,
    string Module,
    string Detail,
    string Entite)
{
    public bool EstSuccess => Variante == VarianteBadgeAudit.Success;
    public bool EstInfo => Variante == VarianteBadgeAudit.Info;
    public bool EstNeutral => Variante == VarianteBadgeAudit.Neutral;
    public bool EstWarn => Variante == VarianteBadgeAudit.Warn;
    public bool EstDanger => Variante == VarianteBadgeAudit.Danger;

    /// <summary>Phrase lue par un lecteur d'écran pour toute la ligne.</summary>
    public string NomAccessible => $"{Horodatage}, {Nom} : {Action}, {Entite}, {Module}. {Detail}";

    /// <param name="maintenantLocal">L'instant présent en heure locale (injecté : « Aujourd'hui »/« Hier » se testent sans horloge).</param>
    public static EntreeJournalLigne Depuis(JournalAuditEntreeApiDto entree, DateTime maintenantLocal)
    {
        var (action, variante) = LibellesAudit.Action(entree.Action);
        return new EntreeJournalLigne(
            FormaterHorodatage(entree.Horodatage, maintenantLocal),
            entree.Horodatage.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss"),
            entree.NomUtilisateur,
            CalculerInitiales(entree.NomUtilisateur),
            variante,
            action,
            LibellesAudit.Module(entree.Module),
            LibellesAudit.Detail(entree.AnciennesValeurs, entree.NouvellesValeurs),
            LibellesAudit.Entite(entree.TypeEntite));
    }

    internal static string FormaterHorodatage(DateTime horodatage, DateTime maintenantLocal)
    {
        var local = horodatage.ToLocalTime();
        var aujourdHui = maintenantLocal.Date;
        if (local.Date == aujourdHui) return $"Aujourd'hui, {local:HH:mm}";
        if (local.Date == aujourdHui.AddDays(-1)) return $"Hier, {local:HH:mm}";
        return local.ToString("dd/MM/yyyy HH:mm");
    }

    internal static string CalculerInitiales(string nomComplet)
    {
        var segments = nomComplet.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length switch
        {
            0 => "?",
            1 => segments[0][..1].ToUpperInvariant(),
            _ => (segments[0][..1] + segments[^1][..1]).ToUpperInvariant(),
        };
    }
}
