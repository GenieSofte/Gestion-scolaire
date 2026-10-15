using System;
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
/// exige un utilisateur.</summary>
public static class JournalAuditDecisions
{
    public static void Ajouter(GenieSoftLocalDbContext contexte, string action, string typeEntite, Guid? entiteId,
        string? nouvellesValeurs, string? anciennesValeurs = null, string module = ModulesAudit.Etablissement)
    {
        if (SessionUtilisateur.UtilisateurId is not { } utilisateurId)
        {
            return;
        }

        contexte.JournauxAudit.Add(new JournalAudit(
            ConfigurationClient.Actuelle.EtablissementId, utilisateurId, action, DateTime.UtcNow,
            module, typeEntite, entiteId, anciennesValeurs, nouvellesValeurs));
    }
}
