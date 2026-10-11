using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

public sealed class EtablissementModel : PageModel
{
    private readonly ServiceLectureDashboard _service;

    public EtablissementModel(ServiceLectureDashboard service) => _service = service;

    public IReadOnlyList<AppareilLecture> Appareils { get; private set; } = [];
    public IReadOnlyList<SynchronisationLecture> HistoriqueSync { get; private set; } = [];

    public async Task OnGetAsync(Guid id, CancellationToken ct)
    {
        Appareils = await _service.ObtenirAppareilsAsync(id, ct);
        HistoriqueSync = await _service.ObtenirHistoriqueSyncAsync(id, ct);
    }
}
