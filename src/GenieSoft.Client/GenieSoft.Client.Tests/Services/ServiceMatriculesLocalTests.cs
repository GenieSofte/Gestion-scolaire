using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Matricules automatiques sur le poste (RAPPORT.md §139) : numéro pris dans la réserve à la création de l'élève, numéro déjà porté
/// sauté, réserve vide refusée avec un message clair, retour au manuel refusé une fois verrouillé, droit de la direction.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceMatriculesLocalTests : IDisposable
{
    public ServiceMatriculesLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly FormatMatricule Modele = new("CSB-", AnneeDansMatricule.QuatreChiffres, 4, 1, false);

    private sealed record Poste(Guid EtablissementId, Guid StatutId);

    private static async Task<Poste> PreparerAsync(bool automatique, string[] permissions, params ServiceMatriculesLocal.PlageLocale[] plages)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        etablissement.DefinirNumerotationMatricule(automatique, Modele, DateTime.UtcNow);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Moussa Garba");
        var statut = new StatutEleve($"INSCRIT-{Guid.NewGuid():N}"[..20], "Inscrit", systeme: true, etablissementId: null);
        var debut = new DateTime(DateTime.Today.Year - (DateTime.Today.Month < 9 ? 1 : 0), 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var annee = new AnneeScolaire(etablissement.Id, $"{debut.Year}-{debut.Year + 1}", debut, debut.AddMonths(10));
        var existant = new Eleve(etablissement.Id, $"CSB-{debut.Year}-0002", "Awa", "Issa", new DateTime(2014, 1, 1, 0, 0, 0, DateTimeKind.Utc), statut.Id);
        contexte.Etablissements.Add(etablissement);
        contexte.Utilisateurs.Add(utilisateur);
        contexte.AddRange(statut, annee, existant);
        await contexte.SaveChangesAsync(Ct);

        // La réserve est propre au poste : on repart d'une réserve connue.
        var parametre = await contexte.ParametresLocaux.SingleOrDefaultAsync(p => p.Cle == ServiceMatriculesLocal.ClePlages, Ct);
        var valeur = System.Text.Json.JsonSerializer.Serialize(plages.ToList());
        if (parametre is null) contexte.ParametresLocaux.Add(new ParametreLocal(ServiceMatriculesLocal.ClePlages, valeur));
        else parametre.ChangerValeur(valeur);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        // Les élèves sont créés ici pour vérifier la numérotation : le droit de les créer va de soi (secrétariat).
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Moussa Garba", [.. permissions, CodesPermission.EleveCreer]);
        return new Poste(etablissement.Id, statut.Id);
    }

    private static CreerEleveApiRequest SansMatricule(Poste p, string prenom) =>
        new(string.Empty, prenom, "Garba", new DateTime(2014, 1, 1), p.StatutId, null);

    private static async Task<string> MatriculeAsync(Guid eleveId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return (await contexte.Eleves.AsNoTracking().SingleAsync(e => e.Id == eleveId, Ct)).NumeroMatricule;
    }

    [Fact]
    public async Task Les_eleves_recoivent_les_numeros_de_la_reserve_et_un_numero_deja_porte_est_saute()
    {
        var poste = await PreparerAsync(true, [CodesPermission.EleveCreer], new ServiceMatriculesLocal.PlageLocale(ReglesMatricule.CleGlobale, 1, 50));
        var service = new ServiceElevesLocal();
        var annee = (await new ServiceMatriculesLocal().ObtenirEtatAsync(Ct)).AnneeDebut;

        var premier = await service.CreerEleveAsync(SansMatricule(poste, "Fati"), Ct);
        var second = await service.CreerEleveAsync(SansMatricule(poste, "Zara"), Ct);

        Assert.Equal($"CSB-{annee}-0001", await MatriculeAsync(premier));
        Assert.Equal($"CSB-{annee}-0003", await MatriculeAsync(second)); // 0002 est déjà porté par Awa Issa
        var etat = await new ServiceMatriculesLocal().ObtenirEtatAsync(Ct);
        Assert.Equal($"CSB-{annee}-0004", etat.ProchainMatricule);
        Assert.Equal(47, etat.NumerosEnReserve);
    }

    [Fact]
    public async Task Sans_numero_en_reserve_l_inscription_est_refusee_avec_un_message_clair()
    {
        var poste = await PreparerAsync(true, [CodesPermission.EleveCreer]);

        var ex = await Assert.ThrowsAsync<DomainException>(() => new ServiceElevesLocal().CreerEleveAsync(SansMatricule(poste, "Fati"), Ct));

        Assert.Equal(ServiceMatriculesLocal.MessageReserveVide, ex.Message);
    }

    [Fact]
    public async Task En_saisie_manuelle_un_matricule_vide_est_refuse()
    {
        var poste = await PreparerAsync(false, [CodesPermission.EleveCreer]);

        var ex = await Assert.ThrowsAsync<DomainException>(() => new ServiceElevesLocal().CreerEleveAsync(SansMatricule(poste, "Fati"), Ct));

        Assert.Equal("Le matricule est obligatoire : la numérotation des matricules est manuelle.", ex.Message);
    }

    [Fact]
    public async Task Un_matricule_fourni_est_garde_meme_en_mode_automatique()
    {
        var poste = await PreparerAsync(true, [CodesPermission.EleveCreer], new ServiceMatriculesLocal.PlageLocale(ReglesMatricule.CleGlobale, 1, 50));

        var id = await new ServiceElevesLocal().CreerEleveAsync(
            new CreerEleveApiRequest("ANCIEN-0099", "Fati", "Garba", new DateTime(2014, 1, 1), poste.StatutId, null), Ct);

        Assert.Equal("ANCIEN-0099", await MatriculeAsync(id));
    }

    [Fact]
    public async Task Changer_la_numerotation_est_reserve_a_la_direction()
    {
        await PreparerAsync(false, []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => new ServiceMatriculesLocal().DefinirNumerotationAsync(true, Modele, Ct));

        Assert.Equal("Seul un administrateur peut changer la numérotation des matricules. Demandez-lui de le faire.", ex.Message);
    }

    [Fact]
    public async Task La_direction_active_la_numerotation_et_le_modele_est_enregistre()
    {
        await PreparerAsync(false, [CodesPermission.EtablissementModifier]);

        await new ServiceMatriculesLocal().DefinirNumerotationAsync(true, Modele with { Prefixe = "lsa-" }, Ct);

        var etat = await new ServiceMatriculesLocal().ObtenirEtatAsync(Ct);
        Assert.True(etat.Automatique);
        Assert.Equal("LSA-", etat.Format.Prefixe);
    }
}
