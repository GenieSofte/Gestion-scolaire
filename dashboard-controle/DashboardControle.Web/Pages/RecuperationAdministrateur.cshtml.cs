using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

/// <summary>Récupération assistée d'un administrateur d'établissement qui a perdu son mot de passe et ses codes de secours
/// (mot de passe oublié, lot 4) : dernier recours, après vérification de l'identité de l'appelant par un canal indépendant.</summary>
public sealed class RecuperationAdministrateurModel : PageModel
{
    public const int LongueurMinMotif = 10;
    public const int LongueurMaxMotif = 300;

    private readonly ILectureAdministrateurs _lecture;
    private readonly ServiceRelaisRecuperationAdministrateur _relais;

    public RecuperationAdministrateurModel(ILectureAdministrateurs lecture, ServiceRelaisRecuperationAdministrateur relais)
    {
        _lecture = lecture;
        _relais = relais;
    }

    [BindProperty]
    public string? Motif { get; set; }

    [BindProperty]
    public bool IdentiteVerifiee { get; set; }

    public EtablissementLecture? Etablissement { get; private set; }
    public AdministrateurLecture? Administrateur { get; private set; }
    public string? MessageErreur { get; private set; }
    public string? ErreurMotif { get; private set; }
    public string? ErreurIdentite { get; private set; }
    public MotDePasseTemporaireSupport? Resultat { get; private set; }

    public async Task OnGetAsync(Guid etablissementId, Guid utilisateurId, CancellationToken ct)
    {
        NePasMettreEnCache();
        await ChargerAsync(etablissementId, utilisateurId, ct);
    }

    public async Task<IActionResult> OnPostAsync(Guid etablissementId, Guid utilisateurId, CancellationToken ct)
    {
        NePasMettreEnCache();
        await ChargerAsync(etablissementId, utilisateurId, ct);
        if (Administrateur is null) return Page();

        var motif = (Motif ?? string.Empty).Trim();
        if (motif.Length < LongueurMinMotif)
            ErreurMotif = $"Décrivez la demande et la vérification faite ({LongueurMinMotif} caractères au moins).";
        else if (motif.Length > LongueurMaxMotif)
            ErreurMotif = $"Le motif ne doit pas dépasser {LongueurMaxMotif} caractères.";
        if (!IdentiteVerifiee)
            ErreurIdentite = "Confirmez que l'identité du demandeur a été vérifiée par un canal indépendant.";
        if (ErreurMotif is not null || ErreurIdentite is not null) return Page();

        var operateur = User.Identity?.Name ?? "opérateur";
        var resultat = await _relais.ReinitialiserAsync(etablissementId, utilisateurId, motif, operateur, ct);
        Resultat = resultat.MotDePasse;
        MessageErreur = resultat.Echec switch
        {
            EchecRecuperation.Aucun => null,
            EchecRecuperation.CompteRefuse => "Ce compte ne peut pas être réinitialisé par le support : il n'est pas administrateur de cet établissement.",
            EchecRecuperation.CompteIntrouvable => "Ce compte n'existe plus dans cet établissement. Revenez à la fiche de l'établissement.",
            _ => "Le serveur GénieSchool ne répond pas pour le moment (il peut être en train de démarrer). Aucun mot de passe n'a été créé : réessayez dans une minute.",
        };
        if (Resultat is not null)
        {
            Motif = null;
            IdentiteVerifiee = false;
        }

        return Page();
    }

    private async Task ChargerAsync(Guid etablissementId, Guid utilisateurId, CancellationToken ct)
    {
        Etablissement = await _lecture.ObtenirEtablissementAsync(etablissementId, ct);
        Administrateur = Etablissement is null ? null : await _lecture.ObtenirAdministrateurAsync(etablissementId, utilisateurId, ct);
        if (Administrateur is null)
            MessageErreur = "Ce compte administrateur est introuvable pour cet établissement.";
    }

    /// <summary>Le mot de passe temporaire n'apparaît que dans la réponse à l'envoi du formulaire : ni le navigateur ni un proxy ne la gardent.</summary>
    private void NePasMettreEnCache()
    {
        Response.Headers.CacheControl = "no-store, no-cache";
        Response.Headers.Pragma = "no-cache";
    }
}
