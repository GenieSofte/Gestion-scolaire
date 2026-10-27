using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace DashboardControle.Web.Pages;

/// <summary>Création (sans code dans l'adresse) ou modification (/FichePays/NE) d'une fiche du référentiel des pays. En
/// modification, le code vient toujours de l'adresse, jamais du formulaire.</summary>
public sealed class FichePaysModel : PageModel
{
    private readonly ServiceLectureDashboard _lecture;
    private readonly ServiceRelaisReferentielPays _relais;
    private readonly ILogger<FichePaysModel> _logger;

    public FichePaysModel(ServiceLectureDashboard lecture, ServiceRelaisReferentielPays relais, ILogger<FichePaysModel> logger)
    {
        _lecture = lecture;
        _relais = relais;
        _logger = logger;
    }

    [BindProperty]
    public SaisieFichePays Saisie { get; set; } = new();

    public string? CodeModifie { get; private set; }
    public bool EstModification => CodeModifie is not null;
    public bool PaysIntrouvable { get; private set; }
    public int NombreEtablissements { get; private set; }
    public string? MessageErreur { get; private set; }
    public IReadOnlyDictionary<string, string> Erreurs { get; private set; } = new Dictionary<string, string>();

    public string? Erreur(string champ) => Erreurs.TryGetValue(champ, out var message) ? message : null;

    /// <summary>Couleurs valides seulement : elles sont injectées dans un attribut style.</summary>
    public IReadOnlyList<string> CouleursApercu =>
        Saisie.ListeCouleurs.Where(c => System.Text.RegularExpressions.Regex.IsMatch(c, "^#[0-9A-F]{6}$")).ToList();

    public async Task OnGetAsync(string? code, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            Saisie = new SaisieFichePays { Devise = "XOF", LangueOfficielle = "Français" };
            return;
        }

        CodeModifie = code.Trim().ToUpperInvariant();
        var pays = await LireAsync(CodeModifie, ct);
        if (pays is not null)
        {
            Saisie = SaisieFichePays.Depuis(pays);
            NombreEtablissements = pays.NombreEtablissements;
        }
    }

    public async Task<IActionResult> OnPostAsync(string? code, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(code))
        {
            CodeModifie = code.Trim().ToUpperInvariant();
            Saisie.Code = CodeModifie;
        }

        Erreurs = ReglesFichePays.Verifier(Saisie, verifierCode: !EstModification);
        if (Erreurs.Count > 0)
        {
            MessageErreur = Erreurs.Count == 1
                ? "La fiche contient une erreur : corrigez le champ signalé."
                : $"La fiche contient {Erreurs.Count} erreurs : corrigez les champs signalés.";
            await ChargerNombreEtablissementsAsync(ct);
            return Page();
        }

        var fiche = Saisie.VersFiche();
        var resultat = EstModification
            ? await _relais.ModifierAsync(CodeModifie!, fiche, ct)
            : await _relais.CreerAsync(Saisie.CodeNormalise, fiche, ct);

        if (!resultat.Reussi)
        {
            MessageErreur = resultat.MessageErreur;
            await ChargerNombreEtablissementsAsync(ct);
            return Page();
        }

        TempData[nameof(PaysModel.MessageSucces)] = EstModification
            ? $"Fiche « {fiche.Nom} » enregistrée : {Pluriel(resultat.EtablissementsMisAJour, "établissement mis", "établissements mis")} à jour, sans toucher aux mentions officielles choisies par les écoles."
            : $"Pays « {fiche.Nom} » ajouté au référentiel : il peut désormais être choisi à la création d'un établissement.";
        return RedirectToPage("/Pays");
    }

    private async Task ChargerNombreEtablissementsAsync(CancellationToken ct)
    {
        if (EstModification)
            NombreEtablissements = (await LireAsync(CodeModifie!, ct))?.NombreEtablissements ?? 0;
    }

    private async Task<PaysLecture?> LireAsync(string code, CancellationToken ct)
    {
        try
        {
            var pays = await _lecture.ObtenirPaysParCodeAsync(code, ct);
            PaysIntrouvable = pays is null;
            return pays;
        }
        catch (NpgsqlException ex)
        {
            _logger.LogWarning(ex, "Lecture de la fiche du pays {Code} impossible", code);
            MessageErreur ??= "La fiche n'a pas pu être chargée : la base de données est injoignable. Réessayez dans un instant.";
            return null;
        }
    }

    private static string Pluriel(int nombre, string singulier, string pluriel) =>
        $"{nombre} {(nombre > 1 ? pluriel : singulier)}";
}
