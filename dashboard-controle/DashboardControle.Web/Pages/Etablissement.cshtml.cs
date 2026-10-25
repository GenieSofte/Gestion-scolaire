using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

public sealed class EtablissementModel : PageModel
{
    private readonly ServiceLectureDashboard _service;
    private readonly ServiceRelaisValidationAppareil _serviceValidation;
    private readonly ServiceRelaisSuspensionEtablissement _serviceSuspension;

    public EtablissementModel(
        ServiceLectureDashboard service,
        ServiceRelaisValidationAppareil serviceValidation,
        ServiceRelaisSuspensionEtablissement serviceSuspension)
    {
        _service = service;
        _serviceValidation = serviceValidation;
        _serviceSuspension = serviceSuspension;
    }

    public EtablissementLecture? Etablissement { get; private set; }
    public IReadOnlyList<AppareilLecture> Appareils { get; private set; } = [];
    public IReadOnlyList<SynchronisationLecture> HistoriqueSync { get; private set; } = [];
    public IReadOnlyList<AdministrateurLecture> Administrateurs { get; private set; } = [];

    public async Task OnGetAsync(Guid id, CancellationToken ct)
    {
        Etablissement = await _service.ObtenirEtablissementAsync(id, ct);
        Appareils = await _service.ObtenirAppareilsAsync(id, ct);
        HistoriqueSync = await _service.ObtenirHistoriqueSyncAsync(id, ct);
        Administrateurs = await _service.ObtenirAdministrateursAsync(id, ct);
    }

    public async Task<IActionResult> OnPostSuspendreAsync([FromRoute] Guid id, string motif, CancellationToken ct)
    {
        await _serviceSuspension.ChangerSuspensionAsync(id, suspendu: true, motif, ct);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostReactiverEtablissementAsync([FromRoute] Guid id, CancellationToken ct)
    {
        await _serviceSuspension.ChangerSuspensionAsync(id, suspendu: false, motif: null, ct);
        return RedirectToPage(new { id });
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
