using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

public interface IServiceConditionsUtilisation
{
    /// <summary>Vrai si l'utilisateur connecté n'a pas encore accepté la version en vigueur des conditions d'utilisation.</summary>
    Task<bool> DoitAccepterAsync(CancellationToken ct);

    /// <summary>Enregistre l'acceptation de la version en vigueur par l'utilisateur connecté (sans effet si c'est déjà fait).</summary>
    Task AccepterAsync(CancellationToken ct);
}

/// <summary>Acceptation des conditions d'utilisation, enregistrée dans la base du poste : elle fonctionne hors ligne et part au
/// serveur à la prochaine synchronisation, qui la journalise (PousserChangementsHandler). Aucune permission requise : chaque
/// utilisateur connecté accepte pour lui-même, et le serveur refuse une acceptation au nom d'un autre.</summary>
public sealed class ServiceConditionsUtilisationLocal : IServiceConditionsUtilisation
{
    public async Task<bool> DoitAccepterAsync(CancellationToken ct)
    {
        if (SessionUtilisateur.UtilisateurId is not { } utilisateurId) return false;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return !await DejaAccepteAsync(contexte, utilisateurId, ct);
    }

    public async Task AccepterAsync(CancellationToken ct)
    {
        var utilisateurId = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Votre session a expiré. Reconnectez-vous pour accepter les conditions d'utilisation.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        if (await DejaAccepteAsync(contexte, utilisateurId, ct)) return;

        contexte.AcceptationsConditions.Add(new AcceptationConditions(
            ConfigurationClient.Actuelle.EtablissementId, utilisateurId, DocumentsLegaux.ConditionsUtilisation,
            DocumentsLegauxClient.VersionConditionsUtilisation, DateTime.UtcNow));
        await contexte.SaveChangesAsync(ct);
    }

    private static Task<bool> DejaAccepteAsync(GenieSoftLocalDbContext contexte, Guid utilisateurId, CancellationToken ct) =>
        contexte.AcceptationsConditions.AnyAsync(a =>
            a.UtilisateurId == utilisateurId
            && a.Document == DocumentsLegaux.ConditionsUtilisation
            && a.Version == DocumentsLegauxClient.VersionConditionsUtilisation
            && !a.EstSupprime, ct);
}
