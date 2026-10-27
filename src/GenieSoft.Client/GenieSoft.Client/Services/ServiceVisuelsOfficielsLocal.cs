using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Signature et cachet de l'établissement sur le poste (RAPPORT.md §127.5, lot 4) : dans la base SQLCipher, jamais dans un fichier en clair.
/// Chaque dépôt, remplacement ou retrait est consigné au journal d'audit avec l'empreinte de l'image, jamais l'image ; le serveur revalide au push le
/// droit, l'image et l'unicité (PousserChangementsHandler).</summary>
public sealed class ServiceVisuelsOfficielsLocal : IServiceVisuelsOfficiels
{
    private const string MessageRefus = "Seule la direction peut gérer la signature et le cachet de l'établissement. Demandez-lui de le faire.";

    public async Task<IReadOnlyList<VisuelOfficielLigne>> ObtenirAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var visuels = await Actifs(contexte).AsNoTracking().OrderByDescending(v => v.DeposeLe).ToListAsync(ct);
        var ids = visuels.Where(v => v.DeposeParId is not null).Select(v => v.DeposeParId!.Value).Distinct().ToList();
        var noms = ids.Count == 0
            ? new Dictionary<Guid, string>()
            : await contexte.Utilisateurs.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.NomComplet, ct);

        // Une seule image par type (deux postes hors ligne ont pu en déposer une chacun avant que le serveur ne tranche) : la plus récente.
        return visuels
            .GroupBy(v => v.Type)
            .Select(g => g.First())
            .Select(v => new VisuelOfficielLigne(v.Type, v.Contenu, v.DeposeLe,
                v.DeposeParId is { } id && noms.TryGetValue(id, out var nom) ? nom : null))
            .ToList();
    }

    public async Task DeposerAsync(TypeVisuelOfficiel type, byte[] png, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementSignatureGerer, MessageRefus);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var maintenant = DateTime.UtcNow;
        var existant = await Actifs(contexte).Where(v => v.Type == type).OrderByDescending(v => v.DeposeLe).FirstOrDefaultAsync(ct);
        string action;
        VisuelOfficiel visuel;
        if (existant is null)
        {
            visuel = VisuelOfficiel.Deposer(ConfigurationClient.Actuelle.EtablissementId, type, png, SessionUtilisateur.UtilisateurId, maintenant);
            contexte.VisuelsOfficiels.Add(visuel);
            action = ActionsAudit.DepotVisuelOfficiel;
        }
        else
        {
            existant.Remplacer(png, SessionUtilisateur.UtilisateurId, maintenant);
            visuel = existant;
            action = ActionsAudit.RemplacementVisuelOfficiel;
        }

        Consigner(contexte, action, visuel);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task RetirerAsync(TypeVisuelOfficiel type, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementSignatureGerer, MessageRefus);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var actifs = await Actifs(contexte).Where(v => v.Type == type).ToListAsync(ct);
        if (actifs.Count == 0)
            throw new DomainException($"Aucune image de {(type == TypeVisuelOfficiel.Cachet ? "cachet" : "signature")} n'est enregistrée sur ce poste.");

        var maintenant = DateTime.UtcNow;
        foreach (var visuel in actifs)
        {
            visuel.Retirer(SessionUtilisateur.UtilisateurId, maintenant);
            Consigner(contexte, ActionsAudit.RetraitVisuelOfficiel, visuel);
        }

        await contexte.SaveChangesAsync(ct);
    }

    public async Task ChoisirSignatureNumeriqueAsync(bool numerique, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementSignatureGerer, MessageRefus);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var etablissement = await contexte.Etablissements.FirstOrDefaultAsync(e => e.Id == etablissementId, ct)
                            ?? throw new DomainException("Établissement introuvable sur ce poste : synchronisez, puis réessayez.");
        etablissement.ModifierSignatureNumeriqueCarte(numerique, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    private static IQueryable<VisuelOfficiel> Actifs(GenieSoftLocalDbContext contexte)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        return contexte.VisuelsOfficiels.Where(v => v.EtablissementId == etablissementId && !v.EstSupprime);
    }

    /// <summary>Le type et l'empreinte de l'image, jamais l'image elle-même.</summary>
    private static void Consigner(GenieSoftLocalDbContext contexte, string action, VisuelOfficiel visuel) =>
        JournalAuditDecisions.Ajouter(contexte, action, nameof(VisuelOfficiel), visuel.Id,
            new Dictionary<string, object?>
            {
                ["Image"] = visuel.Type == TypeVisuelOfficiel.Cachet ? "Cachet" : "Signature",
                ["Empreinte"] = visuel.Empreinte,
            },
            module: ModulesAudit.Etablissement);
}
