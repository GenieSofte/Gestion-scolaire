namespace GenieSoft.Domain.Regles;

/// <summary>Un critère affiché en direct sous le champ « Nouveau mot de passe » (coché au fil de la frappe).</summary>
public sealed record CritereMotDePasse(string Libelle, bool Satisfait);

/// <summary>Règles d'un NOUVEAU mot de passe (RAPPORT.md §102, lot 1A). Fonction pure : la MÊME règle sert au formulaire de Paramètres, au service local hors ligne,
/// à l'écran de première connexion et à l'amorçage — jusqu'ici la longueur n'était contrôlée que par le formulaire (un mot de passe d'un caractère passait à la
/// première connexion). Pas d'exigence de composition (majuscule, chiffre, symbole) : la recommandation actuelle (NIST SP 800-63B) est de refuser les mots de passe
/// évidents plutôt que d'imposer des formes qui poussent à « Motdepasse1! ».</summary>
public static class ReglesMotDePasse
{
    public const string ChampNouveau = "Nouveau";

    public const string ChampConfirmation = "Confirmation";

    public const int LongueurMin = 12;

    public const int LongueurMax = 128;

    /// <summary>Nombre minimal de caractères différents (« aaaaaaaaaaaa » en a un seul).</summary>
    public const int CaracteresDistinctsMin = 5;

    /// <summary>Longueur à partir de laquelle une suite de caractères consécutifs (« 123456 », « abcdef », « 654321 ») est jugée évidente.</summary>
    public const int SuiteEvidente = 6;

    /// <summary>Longueur minimale de l'identifiant pour qu'on le cherche dans le mot de passe (un identifiant de deux lettres en ferait un faux positif trop fréquent).</summary>
    private const int IdentifiantLongueurMin = 3;

    /// <summary>Bases les plus courantes, sans accents ni chiffres : le mot de passe est comparé réduit à ses seules lettres, donc « Motdepasse2026! » est reconnu.
    /// Liste volontairement courte et locale (francophone, Niger, vocabulaire de l'application) ; elle complète les autres règles, elle ne les remplace pas.</summary>
    private static readonly HashSet<string> BasesCourantes = new(StringComparer.Ordinal)
    {
        "MOTDEPASSE", "MOTDEPASSEADMIN", "MONMOTDEPASSE", "PASSWORD", "PASSWORDS", "PASSWORDADMIN", "AZERTY", "AZERTYUIOP", "AZERTYUIOPQSDF", "AZERTYUIOPQSDFGHJKLM",
        "QWERTY", "QWERTYUIOP", "QWERTYUIOPASDF", "ABCDEFGHIJKL", "ADMIN", "ADMINISTRATEUR", "ADMINISTRATOR", "ADMINADMIN", "BIENVENUE", "WELCOME", "BONJOUR",
        "BONJOURBONJOUR", "ECOLE", "ECOLEECOLE", "GENIESOFT", "GENIESCHOOL", "GESTIONSCOLAIRE", "SCOLARITE", "NIAMEY", "NIGER", "LETMEIN", "ILOVEYOU", "SOLEIL", "DOUDOU",
    };

    /// <param name="nouveau">Le mot de passe saisi (jamais nettoyé : un espace de bord est un caractère comme un autre).</param>
    /// <param name="actuel">L'ancien mot de passe en clair, s'il est connu (formulaire de Paramètres) ; null à la première connexion et à l'amorçage.</param>
    /// <param name="identifiant">Le nom d'utilisateur, pour refuser un mot de passe qui le contient ; null si inconnu.</param>
    /// <param name="sujet">Début de phrase des messages (« Le nouveau mot de passe » ; « Le mot de passe » à l'amorçage).</param>
    public static ResultatValidation Valider(string? nouveau, string? actuel = null, string? identifiant = null, string sujet = "Le nouveau mot de passe")
    {
        var resultat = new ResultatValidation();

        if (string.IsNullOrWhiteSpace(nouveau))
        {
            return resultat.AjouterErreur(ChampNouveau, "Saisissez un nouveau mot de passe.");
        }

        if (nouveau.Length < LongueurMin)
        {
            return resultat.AjouterErreur(ChampNouveau, $"{sujet} doit contenir au moins {LongueurMin} caractères (il en a {nouveau.Length}).");
        }

        if (nouveau.Length > LongueurMax)
        {
            return resultat.AjouterErreur(ChampNouveau, $"{sujet} ne doit pas dépasser {LongueurMax} caractères.");
        }

        if (!string.IsNullOrEmpty(actuel) && nouveau == actuel)
        {
            return resultat.AjouterErreur(ChampNouveau, $"{sujet} doit être différent de l'actuel.");
        }

        if (ContientIdentifiant(nouveau, identifiant))
        {
            return resultat.AjouterErreur(ChampNouveau, $"{sujet} ne doit pas contenir votre identifiant.");
        }

        if (EstTropSimple(nouveau))
        {
            return resultat.AjouterErreur(ChampNouveau, "Ce mot de passe est trop simple (caractères répétés, suite évidente ou mot de passe courant). Choisissez-en un autre.");
        }

        return resultat;
    }

    /// <summary>Message sous le champ de confirmation, ou null si les deux saisies concordent.</summary>
    public static string? ErreurConfirmation(string? nouveau, string? confirmation)
    {
        if (string.IsNullOrEmpty(confirmation))
        {
            return "Confirmez le nouveau mot de passe.";
        }

        return confirmation == nouveau ? null : "Les deux mots de passe ne correspondent pas.";
    }

    /// <summary>Les critères affichés en direct. Tous « non satisfaits » tant que rien n'est saisi : une case cochée devant un champ vide serait trompeuse.</summary>
    public static IReadOnlyList<CritereMotDePasse> Evaluer(string? nouveau, string? actuel = null, string? identifiant = null)
    {
        var saisi = !string.IsNullOrEmpty(nouveau);
        var texte = nouveau ?? string.Empty;

        return
        [
            new CritereMotDePasse($"{LongueurMin} caractères au moins", texte.Length >= LongueurMin),
            new CritereMotDePasse("Différent de l'actuel", saisi && (string.IsNullOrEmpty(actuel) || texte != actuel)),
            new CritereMotDePasse("Ne contient pas votre identifiant", saisi && !ContientIdentifiant(texte, identifiant)),
            new CritereMotDePasse("Ni répétition, ni suite évidente, ni mot courant", saisi && !EstTropSimple(texte)),
        ];
    }

    private static bool ContientIdentifiant(string nouveau, string? identifiant)
    {
        var cleIdentifiant = TexteNormalise.Cle(identifiant);
        return cleIdentifiant.Length >= IdentifiantLongueurMin && TexteNormalise.Cle(nouveau).Contains(cleIdentifiant, StringComparison.Ordinal);
    }

    /// <summary>Vrai si le mot de passe est évident : trop peu de caractères différents, un motif répété, une suite de caractères consécutifs ou une base courante.</summary>
    internal static bool EstTropSimple(string motDePasse)
    {
        var minuscules = motDePasse.ToLowerInvariant();

        if (minuscules.Distinct().Count() < CaracteresDistinctsMin)
        {
            return true;
        }

        if (EstMotifRepete(minuscules) || ContientSuiteEvidente(minuscules))
        {
            return true;
        }

        // Réduit aux lettres : « Motdepasse2026! » et « motdepasse » sont la même base.
        var lettres = new string(TexteNormalise.Cle(motDePasse).Where(char.IsLetter).ToArray());
        return BasesCourantes.Contains(lettres);
    }

    /// <summary>« abcabcabcabc » : un même bloc, répété au moins deux fois, remplit tout le mot de passe.</summary>
    private static bool EstMotifRepete(string texte)
    {
        for (var longueurBloc = 1; longueurBloc <= texte.Length / 2; longueurBloc++)
        {
            if (texte.Length % longueurBloc != 0)
            {
                continue;
            }

            var repete = true;
            for (var i = longueurBloc; i < texte.Length && repete; i++)
            {
                repete = texte[i] == texte[i - longueurBloc];
            }

            if (repete)
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContientSuiteEvidente(string texte)
    {
        var montante = 1;
        var descendante = 1;
        for (var i = 1; i < texte.Length; i++)
        {
            montante = texte[i] - texte[i - 1] == 1 ? montante + 1 : 1;
            descendante = texte[i] - texte[i - 1] == -1 ? descendante + 1 : 1;
            if (montante >= SuiteEvidente || descendante >= SuiteEvidente)
            {
                return true;
            }
        }

        return false;
    }
}
