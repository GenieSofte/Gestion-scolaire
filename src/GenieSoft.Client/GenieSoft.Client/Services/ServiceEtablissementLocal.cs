using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IEtablissementRepository (Client.Services).
/// Cas particulier du registre de synchronisation : Etablissement n'est PAS une
/// EntiteEtablissement, c'est l'établissement lui-même (Id == EtablissementId partout
/// ailleurs) — toujours scopé à ConfigurationClient.Actuelle.EtablissementId, jamais
/// paramétré par appelant. L'établissement lui-même est créé côté serveur à l'amorçage
/// (POST api/amorcage/etablissement), jamais par ce repository local : s'il n'est pas
/// encore descendu par une première synchronisation complète, ObtenirEtablissementAsync
/// lève — comportement attendu, sans repli ni création locale préventive.</summary>
public sealed class ServiceEtablissementLocal : IEtablissementRepository
{
    public async Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementRepository(contexte);
        var etablissement = await repository.ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        return new EtablissementApiDto(
            etablissement.Id, etablissement.Nom, (SecteurApi)etablissement.Secteur, etablissement.Ville, etablissement.Region,
            etablissement.Telephone, etablissement.Email, etablissement.LogoUrl, etablissement.NomSignataire,
            etablissement.FonctionSignataire, etablissement.NumeroAgrement, etablissement.SeuilMoyennePassage,
            etablissement.DelaiJustificationAbsenceJours, etablissement.CapaciteMaxClasse,
            etablissement.BlocageBulletinSiImpaye, etablissement.GenerationMatriculeAutomatique);
    }

    public async Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementModifier,
            "Seul un administrateur peut modifier les informations de l'établissement. Demandez-lui de le faire.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementRepository(contexte);
        var etablissement = await repository.ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        // Le numéro d'agrément est une décision DÉFINITIVE (Etablissement.ModifierIdentite le verrouille
        // dès qu'il est défini) : sa toute première définition est tracée dans le journal d'audit, dans
        // la même sauvegarde que la modification elle-même (RAPPORT.md §93, S3/S4).
        var agrementEtaitVide = string.IsNullOrWhiteSpace(etablissement.NumeroAgrement);

        etablissement.ModifierIdentite(requete.Nom, requete.Ville, requete.Region, requete.Telephone, requete.Email,
            requete.LogoUrl, requete.NomSignataire, requete.FonctionSignataire, requete.NumeroAgrement, DateTime.UtcNow);

        if (agrementEtaitVide && !string.IsNullOrWhiteSpace(requete.NumeroAgrement))
        {
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.DefinitionNumeroAgrement, nameof(Domain.Entities.Etablissement),
                etablissement.Id, $"NumeroAgrement={requete.NumeroAgrement}");
        }

        await contexte.SaveChangesAsync(ct);
    }

    public async Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementRepository(contexte);
        var etablissement = await repository.ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        etablissement.ModifierParametresAcademiques(requete.SeuilMoyennePassage, requete.DelaiJustificationAbsenceJours,
            requete.CapaciteMaxClasse, requete.BlocageBulletinSiImpaye, requete.GenerationMatriculeAutomatique, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
