using System;
using System.Collections.Generic;

namespace GenieSoft.Client.Services;

/// <summary>Critères de lecture du journal d'audit (RAPPORT.md §102, lot 1C) : ce que la recherche et les filtres de l'écran demandent à la base. Tout est facultatif ;
/// sans critère, le journal entier est lu, page par page.</summary>
/// <param name="Texte">Recherche libre : nom d'auteur, action, module, type d'entité ou valeur enregistrée (sans tenir compte de la casse ni des accents pour les libellés).</param>
/// <param name="UtilisateurId">Auteur des entrées.</param>
/// <param name="Module">Code du module (« frais », « utilisateur »…).</param>
/// <param name="Action">Code de l'action (« creation », « changement_mot_de_passe »…).</param>
/// <param name="DebutUtc">Entrées à partir de cet instant (inclus), en UTC.</param>
/// <param name="FinUtc">Entrées avant cet instant (exclu), en UTC.</param>
/// <param name="PlusRecentDabord">Ordre chronologique : du plus récent au plus ancien (par défaut).</param>
/// <param name="TriParUtilisateur">Trie par nom d'auteur (puis du plus récent au plus ancien) au lieu de la date.</param>
public sealed record FiltreJournal(
    string? Texte = null, Guid? UtilisateurId = null, string? Module = null, string? Action = null,
    DateTime? DebutUtc = null, DateTime? FinUtc = null, bool PlusRecentDabord = true, bool TriParUtilisateur = false)
{
    /// <summary>Vrai si au moins un critère restreint la lecture (sert à choisir le message d'un résultat vide : « aucune entrée » ou « aucune entrée ne correspond »).</summary>
    public bool ARestreint => !string.IsNullOrWhiteSpace(Texte) || UtilisateurId is not null || !string.IsNullOrEmpty(Module) || !string.IsNullOrEmpty(Action)
        || DebutUtc is not null || FinUtc is not null;
}

/// <summary>Une page de résultats : les entrées demandées et le total correspondant aux critères (pas celui de la page).</summary>
public sealed record PageJournal(IReadOnlyList<JournalAuditEntreeApiDto> Entrees, int Total, int Page, int TaillePage)
{
    public int TotalPages => Total == 0 ? 1 : (Total + TaillePage - 1) / TaillePage;
}

/// <summary>Un auteur d'entrées du journal, pour le filtre « Utilisateur ».</summary>
public sealed record AuteurJournal(Guid Id, string Nom);

/// <summary>Ce que le journal contient réellement, pour proposer des filtres qui ne mènent jamais à une liste vide par construction.</summary>
public sealed record OptionsFiltreJournal(IReadOnlyList<AuteurJournal> Auteurs, IReadOnlyList<string> Modules, IReadOnlyList<string> Actions);
