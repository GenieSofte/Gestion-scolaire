using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IAppareilRepository (Client.Services) — lecture
/// seule, aucune création côté Paramètres (un appareil se crée implicitement à sa première
/// synchro).
///
/// RAPPORT.md §102, lot 1B : la liste dit lequel est CE poste, porte le statut de licence quand il est fiable, et n'est complète que pour qui détient
/// <see cref="CodesPermission.JournalAuditConsulter"/> (le serveur l'exigerait via <see cref="CodesPermission.AppareilConsulter"/> ; le service local, lui, ne
/// contrôlait rien à l'origine : tout utilisateur connecté voyait tous les postes). Sans ce droit, l'utilisateur ne voit que le poste sur lequel il travaille.
/// <see cref="CodesPermission.AppareilConsulter"/> n'est PAS utilisée ici depuis le 2026-10-18 : devenue une permission "socle" accordée à tous les rôles pour la
/// synchro (voir PermissionsSocleSynchronisation, RolePermissionConfiguration.cs), elle ne distingue plus un compte admin d'un compte ordinaire.
/// <see cref="CodesPermission.JournalAuditConsulter"/> reste exclusif à l'Administrateur.</summary>
public sealed class ServiceAppareilsLocal : IAppareilRepository
{
    private readonly Func<Guid> _idDeCePoste;

    /// <param name="idDeCePoste">Substituable par les tests ; défaut : l'identifiant mémorisé sur ce poste (GestionnaireAppareil).</param>
    public ServiceAppareilsLocal(Func<Guid>? idDeCePoste = null)
        => _idDeCePoste = idDeCePoste ?? (() => GestionnaireAppareil.ObtenirOuGenererId(DossierDonneesLocal.Resoudre()));

    public async Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAppareilRepository(contexte);
        var appareils = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        var idDeCePoste = _idDeCePoste();
        var visibles = GardeDroits.Autorise(CodesPermission.JournalAuditConsulter) ? appareils : appareils.Where(a => a.Id == idDeCePoste);

        return visibles
            .Select(a => new AppareilApiDto(
                a.Id, a.NomAppareil, a.TypeAppareil, a.DerniereSync, StatutFiable(a), a.DateDebutAttente, a.EmpreinteSecondaire is not null, a.Id == idDeCePoste))
            .OrderByDescending(a => a.EstCePoste)
            .ThenBy(a => a.NomAppareil, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>« Autorisé » et « Refusé » sont des états explicites : on peut s'y fier. « En attente » est la valeur PAR DÉFAUT de la colonne : une ligne reconstruite par la
    /// synchronisation sans ses champs de licence se lirait « en attente » à tort. On ne l'affiche donc que si la date de début du délai de grâce est connue.</summary>
    internal static StatutLicenceAppareil? StatutFiable(Appareil appareil) => appareil.StatutLicence switch
    {
        StatutLicenceAppareil.Autorise => StatutLicenceAppareil.Autorise,
        StatutLicenceAppareil.Refuse => StatutLicenceAppareil.Refuse,
        StatutLicenceAppareil.EnAttente when appareil.DateDebutAttente is not null => StatutLicenceAppareil.EnAttente,
        _ => null,
    };
}
