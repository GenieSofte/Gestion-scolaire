using System.Security.Claims;
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using QRCoder;

namespace DashboardControle.Web.Pages;

/// <summary>
/// Activation de la double authentification, une seule fois : après le mot de passe, tant qu'aucun secret n'est configuré. La page tire un
/// secret, l'affiche en code QR (et en clé à saisir), puis exige un premier code juste avant de donner la variable à poser dans la
/// configuration du service. Le dashboard n'a pas de base de données : le secret vit dans sa configuration, comme le hachage du mot de passe.
///
/// Tant que la variable n'est pas posée, le dashboard reste FERMÉ : aucune session ne s'ouvre. Une fois un secret configuré, cette page
/// renvoie à la vérification — un mot de passe dérobé ne permet donc jamais d'enrôler un autre téléphone.
/// </summary>
[AllowAnonymous]
[EnableRateLimiting("connexion")]
public sealed class ActiverDoubleAuthentificationModel : PageModel
{
    public const string NomVariable = "CompteAdmin__SecretDoubleAuthentification";

    private static readonly TimeSpan ValiditeSecretPropose = TimeSpan.FromMinutes(10);

    private readonly OptionsCompteAdmin _options;
    private readonly ITimeLimitedDataProtector _protecteur;
    private readonly TimeProvider _horloge;

    public ActiverDoubleAuthentificationModel(IOptions<OptionsCompteAdmin> options, IDataProtectionProvider protection, TimeProvider horloge)
    {
        _options = options.Value;
        _protecteur = protection.CreateProtector("DashboardControle.ActivationDoubleAuthentification").ToTimeLimitedDataProtector();
        _horloge = horloge;
    }

    /// <summary>Le secret proposé, chiffré et limité à 10 minutes : il fait l'aller-retour dans le formulaire sans jamais être stocké.</summary>
    [BindProperty]
    public string SecretProtege { get; set; } = string.Empty;

    [BindProperty]
    public string Code { get; set; } = string.Empty;

    public string? MessageErreur { get; set; }

    public string CleSaisieManuelle { get; private set; } = string.Empty;

    public string ImageQr { get; private set; } = string.Empty;

    public string AdresseConfiguration { get; private set; } = string.Empty;

    /// <summary>Renseigné une fois le premier code vérifié : la valeur à poser dans la configuration du service.</summary>
    public string? SecretAConfigurer { get; private set; }

    [TempData]
    public string? MessageInformation { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (await EtapeDeuxAsync() is not { } etape) return Expiree();
        if (_options.DoubleAuthentificationConfiguree) return RedirectToPage("/Verification");

        var secret = CodeTotp.GenererSecret();
        SecretProtege = _protecteur.Protect(secret, ValiditeSecretPropose);
        Afficher(secret, etape.Identity!.Name!);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (await EtapeDeuxAsync() is not { } etape) return Expiree();
        if (_options.DoubleAuthentificationConfiguree) return RedirectToPage("/Verification");

        string secret;
        try
        {
            secret = _protecteur.Unprotect(SecretProtege);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            MessageInformation = "La page d'activation a expiré (10 minutes). Reconnectez-vous pour obtenir un nouveau code QR.";
            await HttpContext.SignOutAsync(DoubleAuthentification.SchemaEtapeDeux);
            return RedirectToPage("/Connexion");
        }

        if (CodeTotp.Verifier(secret, Code, _horloge.GetUtcNow()) is null)
        {
            Code = string.Empty;
            MessageErreur = "Code incorrect. Vérifiez que vous avez scanné CE code QR et que l'heure du téléphone est juste, puis saisissez le code affiché maintenant.";
            Afficher(secret, etape.Identity!.Name!);
            return Page();
        }

        // Vérifié : le téléphone produit les bons codes. L'étape intermédiaire est fermée — l'accès ne s'ouvrira qu'une fois la variable posée.
        await HttpContext.SignOutAsync(DoubleAuthentification.SchemaEtapeDeux);
        SecretAConfigurer = secret;
        SecretProtege = string.Empty;
        return Page();
    }

    private void Afficher(string secret, string compte)
    {
        CleSaisieManuelle = CodeTotp.FormaterPourSaisie(secret);
        AdresseConfiguration = CodeTotp.AdresseConfiguration(secret, compte);
        using var generateur = new QRCodeGenerator();
        using var donnees = generateur.CreateQrCode(AdresseConfiguration, QRCodeGenerator.ECCLevel.M);
        ImageQr = "data:image/png;base64," + Convert.ToBase64String(new PngByteQRCode(donnees).GetGraphic(6));
    }

    private async Task<ClaimsPrincipal?> EtapeDeuxAsync()
    {
        var resultat = await HttpContext.AuthenticateAsync(DoubleAuthentification.SchemaEtapeDeux);
        return resultat.Succeeded ? resultat.Principal : null;
    }

    private IActionResult Expiree()
    {
        MessageInformation = "Votre session de connexion a expiré. Saisissez à nouveau votre mot de passe.";
        return RedirectToPage("/Connexion");
    }
}
