using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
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
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementRepository(contexte);
        var etablissement = await repository.ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        etablissement.ModifierIdentite(requete.Nom, requete.Ville, requete.Region, requete.Telephone, requete.Email,
            requete.LogoUrl, requete.NomSignataire, requete.FonctionSignataire, requete.NumeroAgrement, DateTime.UtcNow);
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
