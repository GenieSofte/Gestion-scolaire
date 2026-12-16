using System.Reflection;
using GenieSoft.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>L'Api est fermée par défaut : une action sans attribut d'autorisation exige quand même une connexion, et toute porte
/// anonyme est déclarée ici en connaissance de cause.</summary>
[Collection("Api")]
public class ProtectionParDefautTests
{
    /// <summary>Les seules actions ouvertes sans jeton. Chacune a sa propre protection : identifiants (connexion, code de secours, avec
    /// limite par IP) ou clé secrète du dashboard comparée en temps constant. En ajouter une est une décision de sécurité.</summary>
    private static readonly string[] PortesAnonymesAutorisees =
    [
        "AmorcageController.AmorcerEtablissement",
        // Le référentiel des pays pour l'écran d'amorçage (RAPPORT.md §128) : même clé d'amorçage et même limite de débit.
        "AmorcageController.ObtenirPays",
        "AppareilsLicenceController.ChangerStatutLicence",
        "AuthController.SeConnecter",
        "AuthController.RecupererCompte",
        "EtablissementsSuspensionController.ChangerSuspension",
        "RecuperationAssisteeController.Reinitialiser",
        // Rattachement d'un poste neuf à son école par le code affiché au tableau de bord (2026-10-28) : ne donne que le nom de l'école,
        // jamais un accès ; limite de débit par IP.
        "RattachementController.Trouver",
        // Écriture du référentiel des pays par le dashboard (RAPPORT.md §128) : clé du dashboard comparée en temps constant, limite de débit.
        "ReferentielPaysController.Creer",
        "ReferentielPaysController.Modifier",
        // Travail 14b : la version publiée des postes, lue avant toute connexion ; rien de sensible (numéro, adresse, empreinte).
        "VersionPosteController.Obtenir",
        // Page ouverte par le QR d'une carte scolaire (RAPPORT.md §232) : rien de plus que ce qui est imprimé sur une carte valable,
        // ni nom ni photo pour une carte qui ne l'est plus ; lecture seule, limite de débit par IP.
        "VerificationCarteController.Verifier",
    ];

    private readonly GenieSoftApiFactory _fabrique;

    public ProtectionParDefautTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private static IEnumerable<MethodInfo> Actions() =>
        typeof(AuthController).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() is null);

    private static string Nom(MethodInfo action) => $"{action.DeclaringType!.Name}.{action.Name}";

    private static bool EstAnonyme(MethodInfo action) =>
        action.GetCustomAttributes(inherit: true).OfType<IAllowAnonymous>().Any()
        || action.DeclaringType!.GetCustomAttributes(inherit: true).OfType<IAllowAnonymous>().Any();

    [Fact]
    public async Task Une_action_sans_attribut_exige_quand_meme_un_utilisateur_connecte()
    {
        var fournisseur = _fabrique.Services.GetRequiredService<IAuthorizationPolicyProvider>();

        var politique = await fournisseur.GetFallbackPolicyAsync();

        Assert.NotNull(politique);
        Assert.Contains(politique!.Requirements, r => r is DenyAnonymousAuthorizationRequirement);
    }

    [Fact]
    public void Les_portes_anonymes_sont_exactement_celles_declarees()
    {
        var anonymes = Actions().Where(EstAnonyme).Select(Nom).Order().ToArray();

        Assert.Equal(PortesAnonymesAutorisees.Order().ToArray(), anonymes);
    }

    [Fact]
    public void Chaque_action_protegee_porte_une_exigence_explicite()
    {
        // La règle par défaut rattrape un oubli ; ce test le signale quand même, pour qu'aucune action ne se contente d'« être connecté »
        // sans l'avoir décidé (permission précise via [RequierPermission], ou [Authorize] assumé).
        var sansExigence = Actions()
            .Where(a => !EstAnonyme(a))
            .Where(a => !a.GetCustomAttributes(inherit: true).OfType<IAuthorizeData>().Any()
                        && !a.DeclaringType!.GetCustomAttributes(inherit: true).OfType<IAuthorizeData>().Any())
            .Select(Nom)
            .ToArray();

        Assert.Empty(sansExigence);
    }
}
