using System.Text.RegularExpressions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Tout ce qu'une fiche de pays contient, hors son code (fixé à la création). <paramref name="Devise"/> est la monnaie
/// (« XOF ») ; <paramref name="DeviseNationale"/> est la devise de l'État (« Fraternité – Travail – Progrès »).
/// <paramref name="CouleursDrapeau"/> : une à trois couleurs « #RRGGBB » séparées par « ; ».</summary>
public sealed record FichePays(
    string Nom, string IntituleEtat, string? DeviseNationale, string? CouleursDrapeau,
    string MinistereEducation, string? MinistereEnseignementProfessionnel, string? LibelleDirectionRegionale,
    IReadOnlyList<string> Regions, string Devise, string LangueOfficielle, string? OrganismeExamens);

/// <summary>Un pays du référentiel (RAPPORT.md §127.10) : une fiche de DONNÉES, gérée depuis le dashboard de contrôle — ajouter un
/// pays ne demande ni code ni nouvelle version. L'établissement en reçoit une copie (<see cref="Etablissement.AppliquerPays"/>),
/// seule à descendre vers les postes.</summary>
public sealed class Pays : EntiteBase
{
    public const int LongueurNom = 100;
    public const int LongueurIntituleEtat = 100;
    public const int LongueurDeviseNationale = 100;
    public const int LongueurMinistere = 250;
    public const int LongueurLibelleDirectionRegionale = 30;
    public const int LongueurRegion = 100;
    public const int NombreRegionsMax = 60;
    public const int NombreCouleursMax = 3;
    public const int LongueurDevise = 10;
    public const int LongueurLangueOfficielle = 50;
    public const int LongueurOrganismeExamens = 100;

    /// <summary>Séparateur des régions dans la colonne texte <see cref="Regions"/>.</summary>
    public const char SeparateurRegions = '\n';

    /// <summary>Séparateur des couleurs dans <see cref="CouleursDrapeau"/>.</summary>
    public const char SeparateurCouleurs = ';';

    private static readonly Regex FormatCode = new("^[A-Z]{2,3}$", RegexOptions.Compiled);
    private static readonly Regex FormatCouleur = new("^#[0-9A-F]{6}$", RegexOptions.Compiled);

    public string Code { get; private set; } = null!;
    public string Nom { get; private set; } = null!;
    public string IntituleEtat { get; private set; } = null!;
    public string? DeviseNationale { get; private set; }
    public string? CouleursDrapeau { get; private set; }
    public string MinistereEducation { get; private set; } = null!;
    public string? MinistereEnseignementProfessionnel { get; private set; }
    public string? LibelleDirectionRegionale { get; private set; }

    /// <summary>Les régions, une par ligne (<see cref="SeparateurRegions"/>) ; null s'il n'y en a aucune.</summary>
    public string? Regions { get; private set; }

    public string Devise { get; private set; } = null!;
    public string LangueOfficielle { get; private set; } = null!;
    public string? OrganismeExamens { get; private set; }

    public IReadOnlyList<string> ListeRegions => DecouperRegions(Regions);

    private Pays()
    {
    }

    public Pays(string code, FichePays fiche)
    {
        var codeNormalise = (code ?? string.Empty).Trim().ToUpperInvariant();
        if (!FormatCode.IsMatch(codeNormalise))
            throw new DomainException("Le code du pays doit être son code ISO : deux ou trois lettres (ex. NE, ML).");

        var valeurs = Valider(fiche);
        Id = Guid.NewGuid();
        Code = codeNormalise;
        Appliquer(valeurs);
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Remplace la fiche ; le code ne change jamais. Rien n'est modifié si une seule valeur est invalide.</summary>
    public void Modifier(FichePays fiche, DateTime maintenant)
    {
        var valeurs = Valider(fiche);
        Appliquer(valeurs);
        MarquerModifie(maintenant);
    }

    /// <summary>Découpe la colonne des régions (celle du pays ou sa copie dans l'établissement).</summary>
    public static IReadOnlyList<string> DecouperRegions(string? regions) =>
        string.IsNullOrWhiteSpace(regions)
            ? []
            : regions.Split(SeparateurRegions, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private void Appliquer(FichePays valeurs)
    {
        Nom = valeurs.Nom;
        IntituleEtat = valeurs.IntituleEtat;
        DeviseNationale = valeurs.DeviseNationale;
        CouleursDrapeau = valeurs.CouleursDrapeau;
        MinistereEducation = valeurs.MinistereEducation;
        MinistereEnseignementProfessionnel = valeurs.MinistereEnseignementProfessionnel;
        LibelleDirectionRegionale = valeurs.LibelleDirectionRegionale;
        Regions = valeurs.Regions.Count == 0 ? null : string.Join(SeparateurRegions, valeurs.Regions);
        Devise = valeurs.Devise;
        LangueOfficielle = valeurs.LangueOfficielle;
        OrganismeExamens = valeurs.OrganismeExamens;
    }

    /// <summary>Vérifie et normalise toute la fiche AVANT de toucher à l'entité.</summary>
    private static FichePays Valider(FichePays fiche)
    {
        var nom = Obligatoire(fiche.Nom, "Le nom du pays est obligatoire.");
        Garde.Longueur(nom, LongueurNom, "Le nom du pays");
        var intitule = Obligatoire(fiche.IntituleEtat, "L'intitulé officiel de l'État est obligatoire (ex. « République du Niger »).");
        Garde.Longueur(intitule, LongueurIntituleEtat, "L'intitulé officiel de l'État");
        var deviseNationale = Facultatif(fiche.DeviseNationale);
        Garde.Longueur(deviseNationale, LongueurDeviseNationale, "La devise nationale");
        var ministere = Obligatoire(fiche.MinistereEducation, "Le ministère de l'enseignement général est obligatoire.");
        Garde.Longueur(ministere, LongueurMinistere, "Le ministère de l'enseignement général");
        var ministerePro = Facultatif(fiche.MinistereEnseignementProfessionnel);
        Garde.Longueur(ministerePro, LongueurMinistere, "Le ministère de l'enseignement professionnel");
        var libelle = Facultatif(fiche.LibelleDirectionRegionale);
        Garde.Longueur(libelle, LongueurLibelleDirectionRegionale, "Le sigle de la direction régionale");
        var devise = Obligatoire(fiche.Devise, "La monnaie est obligatoire (ex. XOF).");
        Garde.Longueur(devise, LongueurDevise, "La monnaie");
        var langue = Obligatoire(fiche.LangueOfficielle, "La langue officielle est obligatoire.");
        Garde.Longueur(langue, LongueurLangueOfficielle, "La langue officielle");
        var organisme = Facultatif(fiche.OrganismeExamens);
        Garde.Longueur(organisme, LongueurOrganismeExamens, "L'organisme d'examens");

        return new FichePays(nom, intitule, deviseNationale, NormaliserCouleurs(fiche.CouleursDrapeau), ministere, ministerePro, libelle,
            NormaliserRegions(fiche.Regions), devise, langue, organisme);
    }

    private static string? NormaliserCouleurs(string? couleurs)
    {
        if (string.IsNullOrWhiteSpace(couleurs))
            return null;

        var liste = couleurs.Split(SeparateurCouleurs, StringSplitOptions.TrimEntries).Select(c => c.ToUpperInvariant()).ToList();
        if (liste.Count > NombreCouleursMax || liste.Any(c => !FormatCouleur.IsMatch(c)))
            throw new DomainException(
                "Les couleurs du drapeau s'écrivent « #RRGGBB », une à trois, séparées par « ; » (ex. #E05206;#FFFFFF;#0DB02B).");

        return string.Join(SeparateurCouleurs, liste);
    }

    private static IReadOnlyList<string> NormaliserRegions(IReadOnlyList<string>? regions)
    {
        var liste = (regions ?? []).Select(r => (r ?? string.Empty).Trim()).Where(r => r.Length > 0).ToList();
        if (liste.Count > NombreRegionsMax)
            throw new DomainException($"Un pays ne peut pas avoir plus de {NombreRegionsMax} régions.");

        foreach (var region in liste)
            Garde.Longueur(region, LongueurRegion, $"La région « {region[..Math.Min(region.Length, 20)]}… »");

        var doublon = liste.GroupBy(r => r, StringComparer.CurrentCultureIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (doublon is not null)
            throw new DomainException($"La région « {doublon.First()} » figure plusieurs fois dans la liste.");

        return liste;
    }

    private static string Obligatoire(string? valeur, string message) =>
        string.IsNullOrWhiteSpace(valeur) ? throw new DomainException(message) : valeur.Trim();

    private static string? Facultatif(string? valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
}
