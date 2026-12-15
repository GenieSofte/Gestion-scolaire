using System;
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

/// <summary>Capacité d'une classe à l'inscription (RAPPORT.md §136) : refus quand la classe est complète, dépassement réservé à l'administrateur,
/// confirmé, et noté au journal d'audit dans la même transaction. Et le matricule en double, refusé par le service des élèves.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceInscriptionsLocalCapaciteTests : IDisposable
{
    public ServiceInscriptionsLocalCapaciteTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceInscriptionsLocal Service = new();

    private sealed record Poste(Guid EtablissementId, Guid AnneeId, Guid ClasseId, Guid EleveLibreId, Guid StatutId);

    /// <summary>Une classe dont deux places sont occupées, et un troisième élève sans classe.</summary>
    private static async Task<Poste> PreparerAsync(int? capacite, params string[] permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Moussa Garba");
        var statut = new StatutEleve($"INSCRIT-{Guid.NewGuid():N}"[..20], "Inscrit", systeme: true, etablissementId: null);
        var niveau = new NiveauClasse(etablissement.Id, "6e", Cycle.College);
        var annee = new AnneeScolaire(etablissement.Id, "2026-2027", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var classe = new Classe(etablissement.Id, "6e A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General, capacite: capacite);
        Eleve NouvelEleve(string matricule, string prenom) =>
            new(etablissement.Id, matricule, prenom, "Issa", new DateTime(2014, 3, 14, 0, 0, 0, DateTimeKind.Utc), statut.Id);
        var premier = NouvelEleve("CSB-0001", "Awa");
        var second = NouvelEleve("CSB-0002", "Moussa");
        var libre = NouvelEleve("CSB-0003", "Fati");
        contexte.Etablissements.Add(etablissement);
        contexte.Utilisateurs.Add(utilisateur);
        contexte.AddRange(statut, niveau, annee, classe, premier, second, libre);
        contexte.AddRange(
            new Inscription(etablissement.Id, premier.Id, annee.Id, classe.Id, TypeInscription.Nouvelle),
            new Inscription(etablissement.Id, second.Id, annee.Id, classe.Id, TypeInscription.Nouvelle));
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        // Des élèves sont créés ici pour vérifier la capacité et le matricule : le droit de les créer va de soi (secrétariat).
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Moussa Garba", [.. permissions, CodesPermission.EleveCreer]);
        return new Poste(etablissement.Id, annee.Id, classe.Id, libre.Id, statut.Id);
    }

    private static CreerInscriptionApiRequest Requete(Poste p, bool forcer = false) =>
        new(p.EleveLibreId, p.AnneeId, p.ClasseId, TypeInscriptionApi.Nouvelle, forcer);

    private static async Task<int> EffectifAsync(Poste p)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.Inscriptions.CountAsync(i => i.ClasseId == p.ClasseId, Ct);
    }

    [Fact]
    public async Task Une_classe_complete_refuse_l_inscription_avec_un_message_clair()
    {
        var poste = await PreparerAsync(2, CodesPermission.InscriptionCreer);

        var ex = await Assert.ThrowsAsync<ClasseCompleteException>(() => Service.CreerInscriptionAsync(Requete(poste), Ct));

        Assert.Equal("La classe 6e A est complète (2/2 élèves). Seul un administrateur peut inscrire au-delà de la capacité.", ex.Message);
        Assert.False(ex.PeutForcer);
        Assert.Equal(2, await EffectifAsync(poste));
    }

    [Fact]
    public async Task Forcer_sans_etre_administrateur_reste_refuse()
    {
        var poste = await PreparerAsync(2, CodesPermission.InscriptionCreer);

        await Assert.ThrowsAsync<ClasseCompleteException>(() => Service.CreerInscriptionAsync(Requete(poste, forcer: true), Ct));

        Assert.Equal(2, await EffectifAsync(poste));
    }

    [Fact]
    public async Task L_administrateur_est_d_abord_averti_puis_peut_confirmer_et_le_depassement_est_journalise()
    {
        var poste = await PreparerAsync(2, CodesPermission.InscriptionCreer, CodesPermission.EtablissementModifier);

        var ex = await Assert.ThrowsAsync<ClasseCompleteException>(() => Service.CreerInscriptionAsync(Requete(poste), Ct));
        Assert.True(ex.PeutForcer);
        Assert.Equal("La classe 6e A est complète (2/2 élèves).", ex.Message);

        await Service.CreerInscriptionAsync(Requete(poste, forcer: true), Ct);

        Assert.Equal(3, await EffectifAsync(poste));
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var trace = await contexte.JournauxAudit.AsNoTracking()
            .SingleAsync(a => a.EtablissementId == poste.EtablissementId && a.Action == ActionsAudit.DepassementCapacite, Ct);
        Assert.Contains("6e A", trace.NouvellesValeurs);
        Assert.Contains("Fati Issa", trace.NouvellesValeurs);
    }

    [Fact]
    public async Task Une_classe_sans_capacite_n_a_pas_de_limite()
    {
        var poste = await PreparerAsync(null, CodesPermission.InscriptionCreer);

        await Service.CreerInscriptionAsync(Requete(poste), Ct);

        Assert.Equal(3, await EffectifAsync(poste));
    }

    [Fact]
    public async Task Une_place_libre_inscrit_sans_trace_de_depassement()
    {
        var poste = await PreparerAsync(3, CodesPermission.InscriptionCreer);

        await Service.CreerInscriptionAsync(Requete(poste), Ct);

        Assert.Equal(3, await EffectifAsync(poste));
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.False(await contexte.JournauxAudit.AnyAsync(a => a.EtablissementId == poste.EtablissementId && a.Action == ActionsAudit.DepassementCapacite, Ct));
    }

    [Fact]
    public async Task Un_matricule_deja_attribue_est_refuse_par_le_service_des_eleves_casse_et_espaces_ignores()
    {
        var poste = await PreparerAsync(null, CodesPermission.InscriptionCreer, CodesPermission.EleveCreer);

        var ex = await Assert.ThrowsAsync<DomainException>(() => new ServiceElevesLocal().CreerEleveAsync(
            new CreerEleveApiRequest(" csb-0001 ", "Zara", "Moumouni", new DateTime(2014, 1, 1), poste.StatutId, null, null, null, null, null), Ct));

        Assert.Equal("Le matricule csb-0001 est déjà attribué à Awa Issa. Vérifiez-le ou laissez le champ vide.", ex.Message);
    }
}
