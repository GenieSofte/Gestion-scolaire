using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

public sealed class NouvelEtablissementModel : PageModel
{
    private readonly ServiceRelaisAmorcage _service;

    public NouvelEtablissementModel(ServiceRelaisAmorcage service) => _service = service;

    [BindProperty]
    public string CodePays { get; set; } = "NE";

    [BindProperty]
    public string NomEtablissement { get; set; } = string.Empty;

    [BindProperty]
    public int Secteur { get; set; }

    [BindProperty]
    public string NomUtilisateurAdmin { get; set; } = string.Empty;

    [BindProperty]
    public string MotDePasseAdmin { get; set; } = string.Empty;

    [BindProperty]
    public string NomCompletAdmin { get; set; } = string.Empty;

    public string? MessageErreur { get; set; }
    public Guid? EtablissementIdCree { get; set; }

    public void OnGet()
    {
    }

    // Mêmes règles que AmorcerEtablissementValidator (src/GenieSoft.Application/Amorcage/
    // Commands/AmorcerEtablissement/AmorcerEtablissementValidator.cs) — dupliquées ici
    // volontairement (ce projet n'a aucune référence vers GenieSoft.Application).
    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(CodePays)
            || string.IsNullOrWhiteSpace(NomEtablissement) || NomEtablissement.Length > 200
            || string.IsNullOrWhiteSpace(NomUtilisateurAdmin) || NomUtilisateurAdmin.Length > 100
            || string.IsNullOrWhiteSpace(MotDePasseAdmin) || MotDePasseAdmin.Length < 12
            || string.IsNullOrWhiteSpace(NomCompletAdmin) || NomCompletAdmin.Length > 200)
        {
            MessageErreur = "Champs obligatoires manquants ou invalides (mot de passe : 12 caractères minimum).";
            return Page();
        }

        try
        {
            var resultat = await _service.CreerAsync(
                new CommandeNouvelEtablissement(CodePays, NomEtablissement, Secteur, NomUtilisateurAdmin, MotDePasseAdmin, NomCompletAdmin),
                ct);
            EtablissementIdCree = resultat.EtablissementId;
        }
        catch (HttpRequestException ex)
        {
            MessageErreur = $"Échec de la création : {ex.Message}";
        }
        catch (Exception ex) when (ex is TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            MessageErreur = "Échec de la création : réponse inattendue de l'API d'amorçage.";
        }

        return Page();
    }
}
