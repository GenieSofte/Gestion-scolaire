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
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Salaires des enseignants (spec 2026-11-03) : droits contrôlés sur le poste, un seul salaire prévu par enseignant, changements tracés.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceSalairesLocalTests : IDisposable
{
    public ServiceSalairesLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceSalairesLocal Service = new();

    private sealed record Poste(Guid EtablissementId, Guid EnseignantId, Guid ModePaiementId);

    private static async Task<Poste> PreparerAsync(params string[] permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var statut = new StatutEnseignant($"P{Guid.NewGuid():N}"[..10], "Permanent", false, etablissement.Id);
        contexte.StatutsEnseignants.Add(statut);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher("Secret-1234567"), "Mariama Issa");
        contexte.Utilisateurs.Add(utilisateur);
        var enseignant = new Enseignant(etablissement.Id, "Zeinabou", "Moussa", statut.Id);
        contexte.Enseignants.Add(enseignant);
        var especes = new ModePaiement($"ES{Guid.NewGuid():N}"[..8], "Espèces", false, etablissement.Id);
        contexte.ModesPaiement.Add(especes);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Mariama Issa", permissions);
        return new Poste(etablissement.Id, enseignant.Id, especes.Id);
    }

    private static PayerSalaireApiRequest Paiement(Poste poste, Guid? enseignantId = null) =>
        new(enseignantId ?? poste.EnseignantId, new DateTime(2026, 11, 17, 0, 0, 0, DateTimeKind.Utc), poste.ModePaiementId, 150_000m,
            new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc), null, "VIR-001", null);

    private static string Json(IReadOnlyDictionary<string, object?> valeurs) => System.Text.Json.JsonSerializer.Serialize(valeurs);

    [Fact]
    public async Task ObtenirRemunerationsAsync_sans_depense_consulter_est_refuse()
    {
        await PreparerAsync(CodesPermission.EnseignantModifier);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ObtenirRemunerationsAsync(Ct));

        Assert.Equal("Vous n'avez pas le droit de voir les salaires. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task DefinirRemunerationAsync_sans_depense_creer_est_refuse()
    {
        var poste = await PreparerAsync(CodesPermission.DepenseConsulter);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.DefinirRemunerationAsync(poste.EnseignantId, ModeRemuneration.Mensuel, 150_000m, Ct));

        Assert.Equal("Vous n'avez pas le droit de définir un salaire. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task PayerSalaireAsync_sans_depense_creer_est_refuse()
    {
        var poste = await PreparerAsync(CodesPermission.DepenseConsulter);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.PayerSalaireAsync(Paiement(poste), Ct));

        Assert.Equal("Vous n'avez pas le droit de payer un salaire. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task Definir_puis_redefinir_garde_une_seule_ligne_et_trace_l_ancien_et_le_nouveau_montant()
    {
        var poste = await PreparerAsync(CodesPermission.DepenseConsulter, CodesPermission.DepenseCreer);

        await Service.DefinirRemunerationAsync(poste.EnseignantId, ModeRemuneration.Mensuel, 150_000m, Ct);
        await Service.DefinirRemunerationAsync(poste.EnseignantId, ModeRemuneration.Horaire, 2_000m, Ct);

        var remuneration = Assert.Single(await Service.ObtenirRemunerationsAsync(Ct));
        Assert.Equal(new RemunerationApiDto(poste.EnseignantId, ModeRemuneration.Horaire, 2_000m), remuneration);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var audit = await contexte.JournauxAudit.AsNoTracking()
            .Where(a => a.EtablissementId == poste.EtablissementId && a.TypeEntite == nameof(RemunerationEnseignant)).OrderBy(a => a.Horodatage).ToListAsync(Ct);
        Assert.Equal(2, audit.Count);
        Assert.All(audit, a => Assert.Equal(ModulesAudit.Depense, a.Module));
        Assert.Equal(Json(new Dictionary<string, object?> { ["Mode"] = "Mensuel", ["Montant"] = 150_000m }), audit[1].AnciennesValeurs);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Mode"] = "Horaire", ["Montant"] = 2_000m }), audit[1].NouvellesValeurs);
    }

    [Fact]
    public async Task Definir_le_salaire_d_un_enseignant_inconnu_est_refuse()
    {
        await PreparerAsync(CodesPermission.DepenseConsulter, CodesPermission.DepenseCreer);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.DefinirRemunerationAsync(Guid.NewGuid(), ModeRemuneration.Mensuel, 1_000m, Ct));

        Assert.Equal("Enseignant introuvable.", ex.Message);
    }

    [Fact]
    public async Task Payer_cree_une_depense_de_la_categorie_des_salaires_au_nom_de_l_enseignant()
    {
        var poste = await PreparerAsync(CodesPermission.DepenseCreer);

        var id = await Service.PayerSalaireAsync(Paiement(poste), Ct);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var depense = await contexte.Depenses.AsNoTracking().SingleAsync(d => d.Id == id, Ct);
        Assert.Equal(CategorieDepense.IdSalairesEnseignants, depense.CategorieDepenseId);
        Assert.Equal(poste.EnseignantId, depense.EnseignantId);
        Assert.Equal(new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), depense.MoisPaye);
        Assert.Equal("Zeinabou Moussa", depense.Fournisseur);
        Assert.Equal(150_000m, depense.Montant);
    }

    [Fact]
    public async Task Payer_un_enseignant_inconnu_est_refuse()
    {
        var poste = await PreparerAsync(CodesPermission.DepenseCreer);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.PayerSalaireAsync(Paiement(poste, Guid.NewGuid()), Ct));

        Assert.Equal("Enseignant introuvable.", ex.Message);
    }

    [Fact]
    public async Task Payer_un_salaire_mensuel_deja_entierement_paye_est_refuse()
    {
        var poste = await PreparerAsync(CodesPermission.DepenseConsulter, CodesPermission.DepenseCreer);
        await Service.DefinirRemunerationAsync(poste.EnseignantId, ModeRemuneration.Mensuel, 150_000m, Ct);
        await Service.PayerSalaireAsync(Paiement(poste), Ct);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.PayerSalaireAsync(Paiement(poste), Ct));

        Assert.Equal("Le salaire de novembre 2026 de Zeinabou Moussa est déjà entièrement payé.", ex.Message);
    }

    [Fact]
    public async Task Payer_plus_que_le_reste_d_un_salaire_mensuel_est_refuse()
    {
        var poste = await PreparerAsync(CodesPermission.DepenseConsulter, CodesPermission.DepenseCreer);
        await Service.DefinirRemunerationAsync(poste.EnseignantId, ModeRemuneration.Mensuel, 200_000m, Ct);
        await Service.PayerSalaireAsync(Paiement(poste), Ct);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.PayerSalaireAsync(Paiement(poste), Ct));

        Assert.StartsWith("Le montant dépasse le reste à payer (50", ex.Message);
    }

    [Fact]
    public async Task Un_salaire_horaire_n_a_pas_de_plafond()
    {
        var poste = await PreparerAsync(CodesPermission.DepenseConsulter, CodesPermission.DepenseCreer);
        await Service.DefinirRemunerationAsync(poste.EnseignantId, ModeRemuneration.Horaire, 2_000m, Ct);

        await Service.PayerSalaireAsync(Paiement(poste), Ct);
        await Service.PayerSalaireAsync(Paiement(poste), Ct);
    }
}
