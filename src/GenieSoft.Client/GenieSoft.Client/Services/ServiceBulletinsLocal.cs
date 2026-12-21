using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IBulletinRepository — lecture et
/// publication hors ligne, mais <see cref="GenererBulletinsAsync"/> reste
/// délibérément HTTP (voir ce membre) : contrairement à
/// <see cref="PublierBulletinAsync"/> (simple transition d'état sur un
/// bulletin déjà connu du poste, même patron que ServiceEvaluationsLocal.
/// SoumettreEvaluationAsync/ValiderEvaluationAsync), générer un bulletin est
/// un calcul d'agrégat inter-élèves (moyenne de classe, rang) qui a besoin
/// des notes de TOUS les élèves de la classe — potentiellement saisies sur
/// d'autres postes, jamais garanties d'être toutes déjà synchronisées
/// localement. Reproduire ce calcul côté client dupliquerait une logique
/// métier qui doit avoir une seule source de vérité (le serveur).</summary>
public sealed class ServiceBulletinsLocal : IBulletinRepository
{
    private readonly ServiceBulletins _serviceHttp = new();

    public async Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var bulletins = (await new LocalBulletinRepository(contexte).ObtenirTousAsync(etablissementId, ct))
            .Where(b => !classeId.HasValue || b.ClasseId == classeId)
            .Where(b => !periodeId.HasValue || b.PeriodeId == periodeId)
            .Where(b => !eleveId.HasValue || b.EleveId == eleveId)
            .ToList();
        // Un enseignant ne voit que les bulletins des classes dont il est titulaire (RAPPORT.md §146).
        if (await PerimetreSession.ObtenirAsync(contexte, ct) is { } perimetre)
            bulletins = bulletins.Where(b => perimetre.EstTitulaire(b.ClasseId)).ToList();

        var lignesParBulletin = (await new LocalLigneBulletinRepository(contexte).ObtenirTousAsync(etablissementId, ct))
            .GroupBy(l => l.BulletinId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var synthesesParBulletin = (await new LocalSyntheseBulletinRepository(contexte).ObtenirTousAsync(etablissementId, ct))
            .ToDictionary(s => s.BulletinId);

        return bulletins.Select(b => new BulletinApiDto(
            b.Id, b.InscriptionId, b.PeriodeId, b.EleveId, b.ClasseId, b.Version, (StatutBulletinApi)b.Statut,
            (lignesParBulletin.TryGetValue(b.Id, out var lignes) ? lignes : [])
                .Select(l => new LigneBulletinApiDto(
                    l.Id, l.MatiereId, l.NomMatiere, l.Coefficient, l.NomEnseignant,
                    l.MoyenneEleve, l.MoyenneClasse, l.RangMatiere, l.Appreciation))
                .ToList(),
            synthesesParBulletin.TryGetValue(b.Id, out var synthese)
                ? new SyntheseBulletinApiDto(
                    synthese.Id, synthese.MoyenneGenerale, synthese.MoyenneClasse, synthese.Rang,
                    synthese.EffectifClasse, synthese.CommentaireDirection, synthese.Decision)
                : null,
            b.GabaritBulletinId))
            .ToList();
    }

    /// <summary>Délibérément HTTP — voir le commentaire de tête de la classe :
    /// calcul d'agrégat inter-élèves, pas une simple transition d'état
    /// locale.</summary>
    public async Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct)
    {
        await _serviceHttp.GenererBulletinsAsync(classeId, periodeId, ct);
        // La liste se relit en local : sans synchro immédiate, les bulletins tout juste générés n'y sont pas et « Générer » reste affiché.
        try
        {
            await GenieSoft.Client.Composition.ConteneurApplication.Fournisseur
                .GetRequiredService<ServiceSynchronisationArrierePlan>().SynchroniserMaintenantAsync(ct);
        }
        catch (Exception)
        {
            // Générés sur le serveur ; le poste les recevra au prochain cycle de synchronisation.
        }
    }

    public async Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.BulletinPublier, GardeDroits.MessageRefus("publier un bulletin"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var repositoryBulletins = new LocalBulletinRepository(contexte);
        var bulletin = await repositoryBulletins.ObtenirParIdAsync(bulletinId, etablissementId, ct)
            ?? throw new DomainException("Bulletin introuvable.");

        var maintenant = DateTime.UtcNow;
        bulletin.Publier(maintenant);

        if (commentaireDirection is not null || decision is not null)
        {
            var synthese = (await new LocalSyntheseBulletinRepository(contexte).ObtenirTousAsync(etablissementId, ct))
                .SingleOrDefault(s => s.BulletinId == bulletinId);
            synthese?.RenseignerDecision(commentaireDirection, decision, maintenant);
        }

        await contexte.SaveChangesAsync(ct);
    }
}
