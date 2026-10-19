using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IStageRepository.</summary>
public sealed class ServiceStagesLocal : IStageRepository
{
    public async Task<IReadOnlyList<StageApiDto>> ObtenirStagesAsync(Guid? eleveId, Guid? classeId, Guid? anneeScolaireId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStageRepository(contexte);
        var stages = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        // Appliquer les filtres optionnels
        var resultats = stages.AsEnumerable();
        if (eleveId.HasValue)
            resultats = resultats.Where(s => s.EleveId == eleveId.Value);
        if (classeId.HasValue)
            resultats = resultats.Where(s => s.ClasseId == classeId.Value);
        if (anneeScolaireId.HasValue)
            resultats = resultats.Where(s => s.AnneeScolaireId == anneeScolaireId.Value);

        return resultats.Select(s => new StageApiDto(
            s.Id, s.EleveId, s.ClasseId, s.AnneeScolaireId, s.NomEntreprise, s.AdresseEntreprise,
            s.ThemeStage, s.EnseignantTuteurId, s.NomMaitreStage, s.TelephoneMaitreStage, s.EmailMaitreStage,
            s.DateDebut, s.DateFin, s.NoteFinale, s.NoteSur, s.Appreciation, s.EstSupprime)).ToList();
    }

    public async Task<Guid> CreerStageAsync(CreerStageApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.StageCreer, GardeDroits.MessageRefus("créer un stage"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStageRepository(contexte);

        var stage = new Stage(
            etablissementId, requete.EleveId, requete.ClasseId, requete.AnneeScolaireId,
            requete.NomEntreprise, requete.AdresseEntreprise, requete.ThemeStage,
            requete.EnseignantTuteurId, requete.NomMaitreStage, requete.TelephoneMaitreStage,
            requete.EmailMaitreStage, requete.DateDebut, requete.DateFin);

        repository.Ajouter(stage);
        await contexte.SaveChangesAsync(ct);

        return stage.Id;
    }

    public async Task ModifierStageAsync(Guid stageId, ModifierStageApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.StageModifier, GardeDroits.MessageRefus("modifier un stage"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStageRepository(contexte);
        var stage = await repository.ObtenirParIdAsync(stageId, etablissementId, ct)
            ?? throw new DomainException("Stage introuvable.");

        var maintenant = DateTime.UtcNow;
        stage.Modifier(
            requete.NomEntreprise, requete.AdresseEntreprise, requete.ThemeStage,
            requete.EnseignantTuteurId, requete.NomMaitreStage, requete.TelephoneMaitreStage,
            requete.EmailMaitreStage, requete.DateDebut, requete.DateFin,
            requete.NoteFinale, requete.Appreciation, maintenant);

        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverStageAsync(Guid stageId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.StageArchiver, GardeDroits.MessageRefus("archiver un stage"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStageRepository(contexte);
        var stage = await repository.ObtenirParIdAsync(stageId, etablissementId, ct)
            ?? throw new DomainException("Stage introuvable.");

        var maintenant = DateTime.UtcNow;
        stage.MarquerSupprime(SessionUtilisateur.UtilisateurId, maintenant);

        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Annule l'archivage d'un stage (Point 9.1 de l'audit, mécanisme transverse
    /// Archiver/Réactiver) — même permission que l'archivage (CodesPermission.StageArchiver) :
    /// aucun rôle ne détient de permission "reactiver" séparée.</summary>
    public async Task ReactiverStageAsync(Guid stageId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.StageArchiver, GardeDroits.MessageRefus("réactiver un stage"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStageRepository(contexte);
        var stage = await repository.ObtenirParIdAsync(stageId, etablissementId, ct)
            ?? throw new DomainException("Stage introuvable.");

        stage.Restaurer(DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
