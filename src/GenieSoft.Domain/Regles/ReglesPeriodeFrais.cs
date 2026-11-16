namespace GenieSoft.Domain.Regles;

/// <summary>Une période de frais déjà présente (active), pour la détection des doublons.</summary>
public sealed record PeriodeFraisExistante(Guid Id, string Libelle, bool Systeme);

/// <summary>Règles de création et de renommage d'une période de frais (« Annuel », « Trimestre 1 »…) — RAPPORT.md §100, Phase 1. Le code technique
/// n'est jamais saisi : il est DÉRIVÉ du libellé et rendu unique (<see cref="GenererCode"/>), pour qu'il ne diverge jamais du libellé affiché.</summary>
public static class ReglesPeriodeFrais
{
    public const string ChampLibelle = "Libelle";

    public const int LongueurMin = 2;

    public const int LongueurMax = 40;

    /// <summary>Nombre maximal de périodes ACTIVES (fournies par GénieSchool comprises).</summary>
    public const int NombreMax = 12;

    /// <summary>Longueur maximale du code technique (celle de la colonne).</summary>
    public const int CodeLongueurMax = 50;

    public static ResultatValidation Valider(string? libelle, IEnumerable<PeriodeFraisExistante> actives, Guid? ignorerId = null, bool creation = true)
    {
        var resultat = new ResultatValidation();
        var propre = TexteNormalise.Nettoyer(libelle);

        var defaut = ReglesLibelleFrais.Verifier(propre, LongueurMin, LongueurMax, "Le nom de la période", "Trimestre 1");
        if (defaut is not null)
        {
            return resultat.AjouterErreur(ChampLibelle, defaut);
        }

        var existantes = actives.Where(p => p.Id != ignorerId).ToList();
        var cle = TexteNormalise.Cle(propre);
        var equivalente = existantes.FirstOrDefault(p => TexteNormalise.Cle(p.Libelle) == cle);
        if (equivalente is not null)
        {
            return resultat.AjouterErreur(ChampLibelle, $"Une période équivalente existe déjà : « {equivalente.Libelle} ».");
        }

        if (creation && existantes.Count >= NombreMax)
        {
            resultat.AjouterErreur(ChampLibelle, $"Vous avez déjà {NombreMax} périodes : c'est le maximum. Archivez celles qui ne servent plus.");
        }

        return resultat;
    }

    /// <summary>Code dérivé du libellé (« Trimestre 1 » → TRIMESTRE_1), rendu unique face aux codes déjà pris — archivés compris, pour qu'une période
    /// restaurée plus tard ne se retrouve jamais en conflit : « TRIMESTRE_1 », puis « TRIMESTRE_1_2 »…</summary>
    public static string GenererCode(string? libelle, IEnumerable<string> codesExistants)
    {
        var racine = TexteNormalise.CodeDepuisLibelle(libelle);
        if (racine.Length == 0)
        {
            racine = "PERIODE";
        }

        // Garde de la place pour un suffixe numérique (« _12 »).
        if (racine.Length > CodeLongueurMax - 4)
        {
            racine = racine[..(CodeLongueurMax - 4)].TrimEnd('_');
        }

        var pris = new HashSet<string>(codesExistants, StringComparer.OrdinalIgnoreCase);
        var code = racine;
        for (var i = 2; pris.Contains(code); i++)
        {
            code = $"{racine}_{i}";
        }

        return code;
    }

    /// <summary>Vrai pour une période « annuelle » (code ou libellé commençant par ANNUEL ou ANNEE : « Annuel », « Année scolaire ») : celle où se
    /// paient les types de frais payés une seule fois par an.</summary>
    public static bool EstAnnuelle(string? code, string? libelle)
    {
        static bool Annuel(string c) => c.StartsWith("ANNUEL", StringComparison.Ordinal) || c.StartsWith("ANNEE", StringComparison.Ordinal);
        return Annuel(TexteNormalise.CodeDepuisLibelle(code)) || Annuel(TexteNormalise.CodeDepuisLibelle(libelle));
    }
}
