using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

public sealed class EtablissementModel : PageModel
{
    private readonly ServiceLectureDashboard _service;
    private readonly ServiceRelaisValidationAppareil _serviceValidation;

    public EtablissementModel(ServiceLectureDashboard service, ServiceRelaisValidationAppareil serviceValidation)
    {
        _service = service;
        _serviceValidation = serviceValidation;
    }

    public IReadOnlyList<AppareilLecture> Appareils { get; private set; } = [];
    public IReadOnlyList<SynchronisationLecture> HistoriqueSync { get; private set; } = [];

    public async Task OnGetAsync(Guid id, CancellationToken ct)
    {
        Appareils = await _service.ObtenirAppareilsAsync(id, ct);
        HistoriqueSync = await _service.ObtenirHistoriqueSyncAsync(id, ct);
    }

    public async Task<IActionResult> OnPostAutoriserAppareilAsync(Guid id, Guid appareilId, CancellationToken ct)
    {
        await _serviceValidation.ChangerStatutAsync(id, appareilId, autoriser: true, ct);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRefuserAppareilAsync(Guid id, Guid appareilId, CancellationToken ct)
    {
        await _serviceValidation.ChangerStatutAsync(id, appareilId, autoriser: false, ct);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAutoriserAppareilSecondaireAsync(Guid id, Guid appareilId, CancellationToken ct)
    {
        await _serviceValidation.ChangerStatutAsync(id, appareilId, autoriser: true, ct, ciblerSecondaire: true);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRefuserAppareilSecondaireAsync(Guid id, Guid appareilId, CancellationToken ct)
    {
        await _serviceValidation.ChangerStatutAsync(id, appareilId, autoriser: false, ct, ciblerSecondaire: true);
        return RedirectToPage(new { id });
    }
}
