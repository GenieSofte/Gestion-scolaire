using System.Net;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasseParSupport;
using GenieSoft.Domain.Entities;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Security;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Récupération assistée d'un administrateur par le support GénieSchool (mot de passe oublié, lot 4), sur un vrai PostgreSQL.</summary>
[Collection("EtablissementsSuspension")]
public class RecuperationAssisteeTests
{
    private const string Motif = "Rappel au numéro officiel, directeur identifié, courrier tamponné reçu.";
    private readonly EtablissementsSuspensionFactory _fabrique;

    public RecuperationAssisteeTests(EtablissementsSuspensionFactory fabrique) => _fabrique = fabrique;

    /// <summary>Établissement propre à ces tests : ceux de la suspension (même collection) suspendent celui de la fabrique.</summary>
    private Guid _etablissementId;

    private async Task<Guid> CreerCompteAsync(string nomUtilisateur, Guid roleId)
    {
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var etablissement = new Etablissement(new Guid("00000000-0000-0000-0001-000000000001"), $"École récupération {nomUtilisateur}", GenieSoft.Domain.Enums.Secteur.Public);
        contexte.Etablissements.Add(etablissement);
        _etablissementId = etablissement.Id;
        var utilisateur = new Utilisateur(_etablissementId, nomUtilisateur, new PasswordHasher().Hacher("Mot-De-Passe-Oublie-1"), "Compte de test");
        contexte.Utilisateurs.Add(utilisateur);
        contexte.Set<UtilisateurRole>().Add(new UtilisateurRole(_etablissementId, utilisateur.Id, roleId, true, null));
        await contexte.SaveChangesAsync();
        return utilisateur.Id;
    }

    private HttpRequestMessage Requete(Guid utilisateurId, string? cle = EtablissementsSuspensionFactory.CleDashboardDeTest)
    {
        var requete = new HttpRequestMessage(HttpMethod.Post, $"/api/etablissements/{_etablissementId}/administrateurs/{utilisateurId}/reinitialisation-mot-de-passe")
        {
            Content = JsonContent.Create(new RecuperationAssisteeRequeteApi(Motif, "operateur")),
        };
        if (cle is not null) requete.Headers.Add("X-Cle-Dashboard-Etablissements", cle);
        return requete;
    }

    [Fact]
    public async Task Le_support_reinitialise_un_administrateur_qui_se_connecte_avec_le_mot_de_passe_temporaire_et_l_etablissement_le_voit()
    {
        var utilisateurId = await CreerCompteAsync("admin.recupere", RoleConfiguration.IdRoleAdministrateur);
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(Requete(utilisateurId));

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.True(reponse.Headers.CacheControl?.NoStore);
        var resultat = (await reponse.Content.ReadFromJsonAsync<ReinitialiserMotDePasseParSupportResult>())!;
        Assert.Equal("admin.recupere", resultat.NomUtilisateur);

        var connexion = await client.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("admin.recupere", resultat.MotDePasseTemporaire, _etablissementId));
        Assert.Equal(HttpStatusCode.OK, connexion.StatusCode);
        var session = (await connexion.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>())!;
        Assert.True(session.DoitChangerMotDePasse);
        Assert.NotNull(session.ReinitialiseParSupportLe);

        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        Assert.True(await contexte.Set<JournalAudit>().AnyAsync(a => a.EntiteId == utilisateurId && a.Action == "reinitialisation_par_support"));
    }

    [Fact]
    public async Task Sans_la_cle_du_dashboard_rien_n_est_reinitialise()
    {
        var utilisateurId = await CreerCompteAsync("admin.sanscle", RoleConfiguration.IdRoleAdministrateur);

        var reponse = await _fabrique.CreateClient().SendAsync(Requete(utilisateurId, cle: null));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Un_compte_enseignant_ne_passe_pas_par_le_support()
    {
        var utilisateurId = await CreerCompteAsync("enseignant.support", RoleConfiguration.IdRoleEnseignant);

        var reponse = await _fabrique.CreateClient().SendAsync(Requete(utilisateurId));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }
}
