using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Couvre le Point 8.2 de l'audit (PLAN/RECOMMANDATIONS.md, 2026-10-19) : ni
/// CreerCreneauHandler, ni ModifierCreneauHandler, ni ServiceCreneauxEdtLocal n'écrivaient
/// dans IJournalAuditRepository/JournalAuditDecisions — un créneau modifié perdait
/// silencieusement ses anciennes valeurs (CreneauEdt.Modifier les réaffecte directement).
/// Même harnais que ServicesAcademiqueTests (base SQLite réelle, pas de mocks).</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceCreneauxEdtLocalAuditTests : IDisposable
{
    public ServiceCreneauxEdtLocalAuditTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static async Task<(Guid EtablissementId, Guid UtilisateurId)> PreparerAsync(params string[] permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Utilisateur Test");
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Utilisateur Test", permissions);

        return (etablissement.Id, utilisateur.Id);
    }

    private static async Task<List<JournalAudit>> LireAuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).OrderBy(a => a.Horodatage).ToListAsync(Ct);
    }

    [Fact]
    public async Task CreerCreneauAsync_laisse_une_trace_d_audit()
    {
        var (etablissementId, utilisateurId) = await PreparerAsync(CodesPermission.CreneauEdtCreer);
        var service = new ServiceCreneauxEdtLocal();
        var requete = new CreerCreneauApiRequest(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            1, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0), "Salle 12");

        var id = await service.CreerCreneauAsync(requete, Ct);

        var audit = Assert.Single(await LireAuditAsync(etablissementId));
        Assert.Equal(ActionsAudit.Creation, audit.Action);
        Assert.Equal(ModulesAudit.EmploiDuTemps, audit.Module);
        Assert.Equal(nameof(CreneauEdt), audit.TypeEntite);
        Assert.Equal(id, audit.EntiteId);
        Assert.Equal(utilisateurId, audit.UtilisateurId);
        Assert.Contains("Salle 12", audit.NouvellesValeurs);
        Assert.Null(audit.AnciennesValeurs);
    }

    [Fact]
    public async Task ModifierCreneauAsync_laisse_une_trace_d_audit_avec_les_anciennes_valeurs()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.CreneauEdtCreer, CodesPermission.CreneauEdtModifier);
        var service = new ServiceCreneauxEdtLocal();
        var id = await service.CreerCreneauAsync(new CreerCreneauApiRequest(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            1, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0), "Salle 1"), Ct);

        await service.ModifierCreneauAsync(id, new ModifierCreneauApiRequest(
            Guid.NewGuid(), Guid.NewGuid(), 3, new TimeSpan(14, 0, 0), new TimeSpan(15, 0, 0), "Salle 9"), Ct);

        var modification = (await LireAuditAsync(etablissementId)).Single(a => a.Action == ActionsAudit.Modification);
        Assert.Equal(ModulesAudit.EmploiDuTemps, modification.Module);
        Assert.Equal(nameof(CreneauEdt), modification.TypeEntite);
        Assert.Equal(id, modification.EntiteId);
        Assert.Contains("Salle 1", modification.AnciennesValeurs);
        Assert.Contains("Salle 9", modification.NouvellesValeurs);
    }

    [Fact]
    public async Task ArchiverCreneauAsync_laisse_une_trace_d_audit_avec_les_anciennes_valeurs()
    {
        var (etablissementId, _) = await PreparerAsync(CodesPermission.CreneauEdtCreer, CodesPermission.CreneauEdtArchiver);
        var service = new ServiceCreneauxEdtLocal();
        var id = await service.CreerCreneauAsync(new CreerCreneauApiRequest(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            1, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0), "Salle 1"), Ct);

        await service.ArchiverCreneauAsync(id, Ct);

        var archivage = (await LireAuditAsync(etablissementId)).Single(a => a.Action == ActionsAudit.Archivage);
        Assert.Equal(ModulesAudit.EmploiDuTemps, archivage.Module);
        Assert.Equal(nameof(CreneauEdt), archivage.TypeEntite);
        Assert.Equal(id, archivage.EntiteId);
        Assert.Contains("Salle 1", archivage.AnciennesValeurs);
        Assert.Null(archivage.NouvellesValeurs);
    }
}
