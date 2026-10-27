using System.Text.RegularExpressions;

namespace DashboardControle.Web.Services;

/// <summary>Corps JSON attendu par l'API pour une fiche de pays (contrat de GenieSoft.Domain.Entities.FichePays, recopié ici :
/// ce projet n'a aucune référence vers GenieSoft.Domain).</summary>
public sealed record FichePaysEnvoi(
    string Nom,
    string IntituleEtat,
    string? DeviseNationale,
    string? CouleursDrapeau,
    string MinistereEducation,
    string? MinistereEnseignementProfessionnel,
    string? LibelleDirectionRegionale,
    IReadOnlyList<string> Regions,
    string Devise,
    string LangueOfficielle,
    string? OrganismeExamens);

/// <summary>Formulaire « Fiche pays » tel que saisi : tout est facultatif ici (aucune validation implicite d'ASP.NET, dont les
/// messages ne sont pas en français) ; <see cref="ReglesFichePays"/> fait les contrôles, un message par champ.</summary>
public sealed class SaisieFichePays
{
    public string? Code { get; set; }
    public string? Nom { get; set; }
    public string? IntituleEtat { get; set; }
    public string? DeviseNationale { get; set; }
    public string? Couleur1 { get; set; }
    public string? Couleur2 { get; set; }
    public string? Couleur3 { get; set; }
    public string? MinistereEducation { get; set; }
    public string? MinistereEnseignementProfessionnel { get; set; }
    public string? LibelleDirectionRegionale { get; set; }

    /// <summary>Une région par ligne.</summary>
    public string? Regions { get; set; }

    public string? Devise { get; set; }
    public string? LangueOfficielle { get; set; }
    public string? OrganismeExamens { get; set; }

    public IReadOnlyList<string> ListeRegions =>
        (Regions ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public IReadOnlyList<string> ListeCouleurs =>
        new[] { Couleur1, Couleur2, Couleur3 }.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!.Trim().ToUpperInvariant()).ToList();

    public string CodeNormalise => (Code ?? string.Empty).Trim().ToUpperInvariant();

    public FichePaysEnvoi VersFiche() => new(
        Rogner(Nom) ?? string.Empty,
        Rogner(IntituleEtat) ?? string.Empty,
        Rogner(DeviseNationale),
        ListeCouleurs.Count == 0 ? null : string.Join(';', ListeCouleurs),
        Rogner(MinistereEducation) ?? string.Empty,
        Rogner(MinistereEnseignementProfessionnel),
        Rogner(LibelleDirectionRegionale),
        ListeRegions,
        Rogner(Devise) ?? string.Empty,
        Rogner(LangueOfficielle) ?? string.Empty,
        Rogner(OrganismeExamens));

    public static SaisieFichePays Depuis(PaysLecture pays)
    {
        var couleurs = pays.Couleurs;
        return new SaisieFichePays
        {
            Code = pays.Code,
            Nom = pays.Nom,
            IntituleEtat = pays.IntituleEtat,
            DeviseNationale = pays.DeviseNationale,
            Couleur1 = couleurs.ElementAtOrDefault(0),
            Couleur2 = couleurs.ElementAtOrDefault(1),
            Couleur3 = couleurs.ElementAtOrDefault(2),
            MinistereEducation = pays.MinistereEducation,
            MinistereEnseignementProfessionnel = pays.MinistereEnseignementProfessionnel,
            LibelleDirectionRegionale = pays.LibelleDirectionRegionale,
            Regions = string.Join('\n', pays.Regions),
            Devise = pays.Devise,
            LangueOfficielle = pays.LangueOfficielle,
            OrganismeExamens = pays.OrganismeExamens,
        };
    }

    private static string? Rogner(string? valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
}

/// <summary>Mêmes règles que FichePaysValidator (src/GenieSoft.Application/ReferentielPays/Common) et que l'entité Pays, et mêmes
/// messages — dupliquées ici volontairement, comme pour « Nouvel établissement ». Elles évitent un aller-retour vers l'API pour
/// une faute de saisie et rattachent chaque message à son champ ; l'API reste le contrôle qui fait foi.</summary>
public static class ReglesFichePays
{
    public const int LongueurNom = 100;
    public const int LongueurIntituleEtat = 100;
    public const int LongueurDeviseNationale = 100;
    public const int LongueurMinistere = 250;
    public const int LongueurLibelleDirectionRegionale = 30;
    public const int LongueurRegion = 100;
    public const int NombreRegionsMax = 60;
    public const int LongueurDevise = 10;
    public const int LongueurLangueOfficielle = 50;
    public const int LongueurOrganismeExamens = 100;

    private static readonly Regex FormatCode = new("^[A-Z]{2,3}$", RegexOptions.Compiled);
    private static readonly Regex FormatCouleur = new("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

    /// <summary>Erreurs par nom de propriété de <see cref="SaisieFichePays"/> ; vide si la fiche est correcte.</summary>
    public static IReadOnlyDictionary<string, string> Verifier(SaisieFichePays saisie, bool verifierCode)
    {
        var erreurs = new Dictionary<string, string>();

        if (verifierCode && !FormatCode.IsMatch(saisie.CodeNormalise))
            erreurs[nameof(SaisieFichePays.Code)] = "Le code du pays doit être son code ISO : deux ou trois lettres (ex. NE, ML).";

        Obligatoire(erreurs, nameof(SaisieFichePays.Nom), saisie.Nom, LongueurNom, "Le nom du pays est obligatoire.", "Le nom du pays");
        Obligatoire(erreurs, nameof(SaisieFichePays.IntituleEtat), saisie.IntituleEtat, LongueurIntituleEtat,
            "L'intitulé officiel de l'État est obligatoire (ex. « République du Niger ») : il ouvre l'en-tête des documents officiels.",
            "L'intitulé officiel de l'État");
        Facultatif(erreurs, nameof(SaisieFichePays.DeviseNationale), saisie.DeviseNationale, LongueurDeviseNationale, "La devise nationale");
        Obligatoire(erreurs, nameof(SaisieFichePays.MinistereEducation), saisie.MinistereEducation, LongueurMinistere,
            "Le ministère de l'enseignement général est obligatoire.", "Le ministère de l'enseignement général");
        Facultatif(erreurs, nameof(SaisieFichePays.MinistereEnseignementProfessionnel), saisie.MinistereEnseignementProfessionnel,
            LongueurMinistere, "Le ministère de l'enseignement professionnel");
        Facultatif(erreurs, nameof(SaisieFichePays.LibelleDirectionRegionale), saisie.LibelleDirectionRegionale,
            LongueurLibelleDirectionRegionale, "Le sigle de la direction régionale");
        Obligatoire(erreurs, nameof(SaisieFichePays.Devise), saisie.Devise, LongueurDevise, "La monnaie est obligatoire (ex. XOF).", "La monnaie");
        Obligatoire(erreurs, nameof(SaisieFichePays.LangueOfficielle), saisie.LangueOfficielle, LongueurLangueOfficielle,
            "La langue officielle est obligatoire.", "La langue officielle");
        Facultatif(erreurs, nameof(SaisieFichePays.OrganismeExamens), saisie.OrganismeExamens, LongueurOrganismeExamens, "L'organisme d'examens");

        foreach (var (champ, valeur, rang) in new[]
                 {
                     (nameof(SaisieFichePays.Couleur1), saisie.Couleur1, "première"),
                     (nameof(SaisieFichePays.Couleur2), saisie.Couleur2, "deuxième"),
                     (nameof(SaisieFichePays.Couleur3), saisie.Couleur3, "troisième"),
                 })
        {
            if (!string.IsNullOrWhiteSpace(valeur) && !FormatCouleur.IsMatch(valeur.Trim()))
                erreurs[champ] = $"La {rang} couleur doit s'écrire « #RRGGBB » (ex. #E05206).";
        }

        var regions = saisie.ListeRegions;
        var tropLongue = regions.FirstOrDefault(r => r.Length > LongueurRegion);
        var doublon = regions.GroupBy(r => r, StringComparer.CurrentCultureIgnoreCase).FirstOrDefault(g => g.Count() > 1)?.Key;
        if (regions.Count > NombreRegionsMax)
            erreurs[nameof(SaisieFichePays.Regions)] = $"Un pays ne peut pas avoir plus de {NombreRegionsMax} régions.";
        else if (tropLongue is not null)
            erreurs[nameof(SaisieFichePays.Regions)] = $"La région « {tropLongue[..20]}… » ne peut pas dépasser {LongueurRegion} caractères.";
        else if (doublon is not null)
            erreurs[nameof(SaisieFichePays.Regions)] = $"La région « {doublon} » figure plusieurs fois dans la liste.";

        return erreurs;
    }

    private static void Obligatoire(Dictionary<string, string> erreurs, string champ, string? valeur, int max, string messageVide, string libelle)
    {
        if (string.IsNullOrWhiteSpace(valeur))
            erreurs[champ] = messageVide;
        else
            Facultatif(erreurs, champ, valeur, max, libelle);
    }

    private static void Facultatif(Dictionary<string, string> erreurs, string champ, string? valeur, int max, string libelle)
    {
        if (valeur is not null && valeur.Trim().Length > max)
            erreurs[champ] = $"{libelle} ne peut pas dépasser {max} caractères.";
    }
}
