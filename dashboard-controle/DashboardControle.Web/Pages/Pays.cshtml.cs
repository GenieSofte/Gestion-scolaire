using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace DashboardControle.Web.Pages;

/// <summary>Référentiel des pays (RAPPORT.md §127.10) : un pays se crée et se corrige ici, sans toucher au code.</summary>
public sealed class PaysModel : PageModel
{
    private readonly ServiceLectureDashboard _service;
    private readonly ILogger<PaysModel> _logger;

    public PaysModel(ServiceLectureDashboard service, ILogger<PaysModel> logger)
    {
        _service = service;
        _logger = logger;
    }

    public IReadOnlyList<PaysLecture> Pays { get; private set; } = [];

    [TempData]
    public string? MessageSucces { get; set; }

    public string? MessageErreur { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        try
        {
            Pays = await _service.ObtenirPaysAsync(ct);
        }
        catch (NpgsqlException ex)
        {
            _logger.LogWarning(ex, "Lecture du référentiel des pays impossible");
            MessageErreur = "La liste des pays n'a pas pu être chargée : la base de données est injoignable. Réessayez dans un instant.";
        }
    }
}
