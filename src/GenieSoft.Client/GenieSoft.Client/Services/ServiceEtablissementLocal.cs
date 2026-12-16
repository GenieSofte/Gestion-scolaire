using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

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
            etablissement.BlocageBulletinSiImpaye, etablissement.GenerationMatriculeAutomatique,
            etablissement.NomPays, etablissement.ListeRegionsPays, etablissement.CouleursDrapeau,
            etablissement.LibelleDirectionRegionalePays, etablissement.IntituleEtat, etablissement.DeviseNationale,
            etablissement.MinistereGeneral, etablissement.MinistereProfessionnel, etablissement.DirectionRegionale,
            etablissement.CouleurCarte, etablissement.SignatureNumeriqueCarte, etablissement.CleVerificationCarte, etablissement.NoteConduiteParDefaut,
            etablissement.CoefficientConduite, etablissement.LogoCarteEnTete, etablissement.CodeEcoleCarte);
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

        if (requete.Mentions is { } mentions)
            etablissement.ModifierMentionsOfficielles(mentions.IntituleEtat, mentions.DeviseNationale, mentions.MinistereGeneral,
                mentions.MinistereProfessionnel, mentions.DirectionRegionale, DateTime.UtcNow);

        if (requete.CouleurCarte is { } couleur)
            etablissement.ModifierCouleurCarte(couleur, DateTime.UtcNow);

        if (requete.LogoCarteEnTete is { } enTete)
            etablissement.ModifierLogoCarteEnTete(enTete, DateTime.UtcNow);

        if (agrementEtaitVide && !string.IsNullOrWhiteSpace(requete.NumeroAgrement))
        {
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.DefinitionNumeroAgrement, nameof(Domain.Entities.Etablissement),
                etablissement.Id, new Dictionary<string, object?> { ["NumeroAgrement"] = requete.NumeroAgrement });
        }

        await contexte.SaveChangesAsync(ct);
    }

    private static IReadOnlyDictionary<string, object?> ValeursReglages(decimal seuil, int delai, int capacite, bool blocage, decimal? conduite,
        decimal? coefficientConduite) =>
        new Dictionary<string, object?>
        {
            ["Seuil"] = seuil,
            ["DelaiJustificationJours"] = delai,
            ["CapaciteMaxClasse"] = capacite,
            ["BlocageBulletinSiImpaye"] = blocage,
            ["NoteConduiteParDefaut"] = conduite,
            ["CoefficientConduite"] = coefficientConduite,
        };

    /// <summary>Enregistre les réglages académiques : droit <c>etablissement.modifier</c>, bornes du Domaine (seuil de 0 à 20 par pas de
    /// 0,25, délai de 0 à 365 jours, capacité de 1 à 500 — RAPPORT.md §96), audit des valeurs avant/après dans la même sauvegarde.
    /// Le mode de génération du matricule est transmis tel quel : il n'a aucun effet tant que la génération automatique n'existe pas.</summary>
    public async Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementModifier, GardeDroits.MessageRefus("modifier les réglages académiques"));
        ReglesParametresAcademiques.Valider(requete.SeuilMoyennePassage, requete.DelaiJustificationAbsenceJours, requete.CapaciteMaxClasse).LeverSiInvalide();
        ReglesParametresAcademiques.ValiderNoteConduiteParDefaut(requete.NoteConduiteParDefaut).LeverSiInvalide();
        ReglesParametresAcademiques.ValiderCoefficientConduite(requete.CoefficientConduite).LeverSiInvalide();

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementRepository(contexte);
        var etablissement = await repository.ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        var aChange = etablissement.SeuilMoyennePassage != requete.SeuilMoyennePassage
            || etablissement.DelaiJustificationAbsenceJours != requete.DelaiJustificationAbsenceJours
            || etablissement.CapaciteMaxClasse != requete.CapaciteMaxClasse
            || etablissement.BlocageBulletinSiImpaye != requete.BlocageBulletinSiImpaye
            || etablissement.NoteConduiteParDefaut != requete.NoteConduiteParDefaut
            || etablissement.CoefficientConduite != requete.CoefficientConduite;
        var anciennes = ValeursReglages(etablissement.SeuilMoyennePassage, etablissement.DelaiJustificationAbsenceJours,
            etablissement.CapaciteMaxClasse, etablissement.BlocageBulletinSiImpaye, etablissement.NoteConduiteParDefaut,
            etablissement.CoefficientConduite);
        etablissement.ModifierParametresAcademiques(requete.SeuilMoyennePassage, requete.DelaiJustificationAbsenceJours,
            requete.CapaciteMaxClasse, requete.BlocageBulletinSiImpaye, requete.GenerationMatriculeAutomatique, DateTime.UtcNow, requete.NoteConduiteParDefaut,
            requete.CoefficientConduite);

        if (aChange)
        {
            var nouvelles = ValeursReglages(requete.SeuilMoyennePassage, requete.DelaiJustificationAbsenceJours,
                requete.CapaciteMaxClasse, requete.BlocageBulletinSiImpaye, requete.NoteConduiteParDefaut,
                requete.CoefficientConduite);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Domain.Entities.Etablissement), etablissement.Id,
                nouvelles, anciennes, ModulesAudit.Academique);
        }

        await contexte.SaveChangesAsync(ct);
    }
}
