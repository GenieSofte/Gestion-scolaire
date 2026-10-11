using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

public sealed class IndexModel : PageModel
{
    private readonly ServiceLectureDashboard _service;

    public IndexModel(ServiceLectureDashboard service) => _service = service;

    public IReadOnlyList<EtablissementLecture> Etablissements { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        Etablissements = await _service.ObtenirEtablissementsAsync(ct);
    }
}
