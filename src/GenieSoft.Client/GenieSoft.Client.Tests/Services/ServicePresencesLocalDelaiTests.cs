using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Délai de justification d'une absence appliqué sur le poste (RAPPORT.md §138) : dans le délai, justifiée ; au-delà, refusée,
/// sauf pour la direction, et alors notée au journal d'audit.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServicePresencesLocalDelaiTests : IDisposable
{
    public ServicePresencesLocalDelaiTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServicePresencesLocal Service = new();
    private static readonly JustifierPresenceApiRequest Justifiee = new(StatutJustificationApi.Justifiee);

    /// <summary>Une absence datée d'il y a <paramref name="ilYaJours"/> jours ; délai de l'établissement : 5 jours (valeur par défaut).</summary>
    private static async Task<(Guid EtablissementId, Guid PresenceId)> PreparerAsync(int ilYaJours, params string[] permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Moussa Garba");
        var statut = new StatutEleve($"INSCRIT-{Guid.NewGuid():N}"[..20], "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "CSB-0001", "Awa", "Issa", new DateTime(2014, 3, 14, 0, 0, 0, DateTimeKind.Utc), statut.Id);
        var presence = new Presence(etablissement.Id, eleve.Id, Guid.NewGuid(), DateTime.Today.AddDays(-ilYaJours), StatutPresence.Absent,
            justificationStatut: StatutJustification.EnAttente);
        contexte.Etablissements.Add(etablissement);
        contexte.Utilisateurs.Add(utilisateur);
        contexte.AddRange(statut, eleve, presence);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Moussa Garba", permissions);
        return (etablissement.Id, presence.Id);
    }

    private static async Task<StatutJustification?> JustificationAsync(Guid presenceId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return (await contexte.Presences.AsNoTracking().SingleAsync(p => p.Id == presenceId, Ct)).JustificationStatut;
    }

    [Fact]
    public async Task Le_dernier_jour_du_delai_l_absence_est_justifiee()
    {
        var (_, presenceId) = await PreparerAsync(5, CodesPermission.PresenceJustifier);

        await Service.JustifierAsync(presenceId, Justifiee, Ct);

        Assert.Equal(StatutJustification.Justifiee, await JustificationAsync(presenceId));
    }

    [Fact]
    public async Task Apres_le_delai_la_justification_est_refusee_avec_un_message_clair()
    {
        var (_, presenceId) = await PreparerAsync(6, CodesPermission.PresenceJustifier);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.JustifierAsync(presenceId, Justifiee, Ct));

        Assert.StartsWith("Le délai de justification (5 jours) est dépassé pour l'absence du ", ex.Message);
        Assert.Equal(StatutJustification.EnAttente, await JustificationAsync(presenceId));
    }

    [Fact]
    public async Task La_direction_peut_justifier_hors_delai_et_c_est_note_au_journal()
    {
        var (etablissementId, presenceId) = await PreparerAsync(30, CodesPermission.PresenceJustifier, CodesPermission.PresenceJustifierHorsDelai);

        await Service.JustifierAsync(presenceId, Justifiee, Ct);

        Assert.Equal(StatutJustification.Justifiee, await JustificationAsync(presenceId));
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var trace = await contexte.JournauxAudit.AsNoTracking()
            .SingleAsync(a => a.EtablissementId == etablissementId && a.Action == ActionsAudit.JustificationHorsDelai, Ct);
        Assert.Contains("Awa Issa", trace.NouvellesValeurs);
    }

    [Fact]
    public async Task Marquer_non_justifiee_hors_delai_reste_permis()
    {
        var (_, presenceId) = await PreparerAsync(30, CodesPermission.PresenceJustifier);

        await Service.JustifierAsync(presenceId, new JustifierPresenceApiRequest(StatutJustificationApi.NonJustifiee), Ct);

        Assert.Equal(StatutJustification.NonJustifiee, await JustificationAsync(presenceId));
    }
}
