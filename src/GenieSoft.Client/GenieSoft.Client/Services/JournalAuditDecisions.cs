using System;
using System.Collections.Generic;
using System.Text.Json;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Trace « qui a pris quelle décision définitive, et quand » (RAPPORT.md §93, S4). L'entrée
/// est AJOUTÉE AU CONTEXTE de l'appelant, donc enregistrée dans la même sauvegarde — et la même
/// transaction — que la décision elle-même : jamais de décision sans trace, jamais de trace sans
/// décision. Synchronisée comme le reste (<see cref="JournalAudit"/> est une entité synchronisable).
/// Sans session ouverte (tests, amorçage), aucune entrée n'est écrite : <see cref="JournalAudit"/>
/// exige un utilisateur.
///
/// <see cref="Ajouter"/> prend des paires clé/valeur et les sérialise elle-même en JSON — jamais une
/// chaîne pré-formatée par l'appelant. Corrige un bug réel (2026-10-17, signalé par l'utilisateur :
/// "22P02 invalid input syntax for type json") : chaque appelant construisait jusqu'ici un texte
/// "Clé=Valeur;Clé=Valeur" à la main pour ce qui correspond à <see cref="JournalAudit.NouvellesValeurs"/>/
/// <see cref="JournalAudit.AnciennesValeurs"/>, des colonnes Postgres typées jsonb — valide pour
/// SQLite (local, aucune vérification de type), mais rejeté par le serveur dès la synchronisation.
/// Avec une signature qui n'accepte plus de chaîne brute, ce piège ne peut plus se reproduire pour un
/// futur appelant.</summary>
public static class JournalAuditDecisions
{
    public static void Ajouter(GenieSoftLocalDbContext contexte, string action, string typeEntite, Guid? entiteId,
        IReadOnlyDictionary<string, object?>? nouvellesValeurs, IReadOnlyDictionary<string, object?>? anciennesValeurs = null,
        string module = ModulesAudit.Etablissement)
    {
        if (SessionUtilisateur.UtilisateurId is not { } utilisateurId)
        {
            return;
        }

        contexte.JournauxAudit.Add(new JournalAudit(
            ConfigurationClient.Actuelle.EtablissementId, utilisateurId, action, DateTime.UtcNow,
            module, typeEntite, entiteId,
            anciennesValeurs is null ? null : JsonSerializer.Serialize(anciennesValeurs),
            nouvellesValeurs is null ? null : JsonSerializer.Serialize(nouvellesValeurs)));
    }
}
