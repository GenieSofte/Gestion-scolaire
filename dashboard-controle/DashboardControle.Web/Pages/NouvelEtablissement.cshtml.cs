using System.Net;
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace DashboardControle.Web.Pages;

public sealed class NouvelEtablissementModel : PageModel
{
    private readonly ServiceRelaisAmorcage _service;
    private readonly ServiceLectureDashboard _lecture;
    private readonly ILogger<NouvelEtablissementModel> _logger;

    public NouvelEtablissementModel(ServiceRelaisAmorcage service, ServiceLectureDashboard lecture, ILogger<NouvelEtablissementModel> logger)
    {
        _service = service;
        _lecture = lecture;
        _logger = logger;
    }

    [BindProperty]
    public string? CodePays { get; set; }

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

    /// <summary>Pays proposés (référentiel, RAPPORT.md §127.10) : l'établissement reçoit la fiche du pays choisi.</summary>
    public IReadOnlyList<PaysLecture> Pays { get; private set; } = [];

    public string? MessageErreur { get; set; }

    /// <summary>Erreurs par champ (<see cref="ReglesNouvelEtablissement"/>), affichées sous chacun.</summary>
    public IReadOnlyDictionary<string, string> Erreurs { get; private set; } = new Dictionary<string, string>();

    public string? Erreur(string champ) => Erreurs.TryGetValue(champ, out var message) ? message : null;

    public Guid? EtablissementIdCree { get; set; }
    public string? NomEtablissementCree { get; set; }

    /// <summary>« K7PM-4XQ2 » : à transmettre à qui installe les postes de l'école (premier lancement de GénieSchool).</summary>
    public string? CodeRattachementCree { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        await ChargerPaysAsync(ct);
        // Aucun pays préféré dans le code : il fixe les mentions officielles de l'école, l'opérateur le choisit (sauf s'il est seul).
        CodePays = Pays.Count == 1 ? Pays[0].Code : null;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        await ChargerPaysAsync(ct);
        if (MessageErreur is not null)
            return Page();

        Erreurs = ReglesNouvelEtablissement.Verifier(
            CodePays, Pays.Select(p => p.Code).ToList(), NomEtablissement, Secteur, NomUtilisateurAdmin, MotDePasseAdmin, NomCompletAdmin);
        if (Erreurs.Count > 0)
        {
            MessageErreur = Erreurs.Count == 1
                ? "Échec de la création : corrigez le champ signalé."
                : $"Échec de la création : corrigez les {Erreurs.Count} champs signalés.";
            return Page();
        }

        try
        {
            var resultat = await _service.CreerAsync(
                new CommandeNouvelEtablissement(CodePays!, NomEtablissement, Secteur, NomUtilisateurAdmin, MotDePasseAdmin, NomCompletAdmin),
                ct);
            EtablissementIdCree = resultat.EtablissementId;
            NomEtablissementCree = NomEtablissement;
            CodeRattachementCree = resultat.CodeRattachement is { Length: 8 } code ? $"{code[..4]}-{code[4..]}" : resultat.CodeRattachement;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Échec de l'amorçage d'un établissement ({Statut})", ex.StatusCode);
            MessageErreur = ex.StatusCode switch
            {
                HttpStatusCode.BadRequest => "Échec de la création : une information est refusée par le serveur. Vérifiez les champs puis réessayez.",
                HttpStatusCode.Conflict => "Échec de la création : cet établissement ou cet administrateur existe déjà.",
                HttpStatusCode.Unauthorized =>
                    "Échec de la création : le serveur GénieSchool a refusé l'accès du dashboard (clé d'amorçage incorrecte). Contactez l'administrateur technique.",
                HttpStatusCode.TooManyRequests => "Échec de la création : trop de créations en peu de temps. Patientez quelques minutes puis réessayez.",
                null => "Échec de la création : le serveur GénieSchool est injoignable. Vérifiez la connexion puis réessayez.",
                _ => "Échec de la création : le serveur GénieSchool a rencontré un problème. Réessayez dans un instant.",
            };
        }
        catch (Exception ex) when (ex is TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Réponse inattendue de l'API d'amorçage");
            MessageErreur = "Échec de la création : le serveur GénieSchool n'a pas répondu comme prévu. Vérifiez la liste des établissements avant de réessayer.";
        }

        return Page();
    }

    private async Task ChargerPaysAsync(CancellationToken ct)
    {
        try
        {
            Pays = await _lecture.ObtenirPaysAsync(ct);
            if (Pays.Count == 0)
                MessageErreur = "Aucun pays dans le référentiel : ajoutez d'abord le pays de l'établissement (menu Pays).";
        }
        catch (NpgsqlException ex)
        {
            _logger.LogWarning(ex, "Lecture du référentiel des pays impossible");
            MessageErreur = "La liste des pays n'a pas pu être chargée : la base de données est injoignable. Réessayez dans un instant.";
        }
    }
}
