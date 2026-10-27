using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Une donnée de la carte : l'étiquette discrète au-dessus de la valeur. <paramref name="Corps"/> en points ; un retour à la ligne dans la
/// valeur la répartit sur deux lignes (nom long).</summary>
public sealed record ChampCarte(string Etiquette, TexteExposant Valeur, double Corps, bool Gras = false)
{
    /// <summary>Le corps en pixels de la page (96 par pouce), pour la vue.</summary>
    public double Taille => Corps * 96 / 72;

    /// <summary>L'exposant de « 4ᵉ B », à peine plus que la moitié de la valeur (maquette).</summary>
    public double TailleExposant => Taille * 0.52;

    /// <summary>Après l'exposant, la maquette laisse un espace de plus avant la lettre de la classe (« 4ᵉ  B »).</summary>
    public string EspaceApresExposant => Valeur.Exposant.Length > 0 && Valeur.Apres.StartsWith(' ') ? " " : string.Empty;

    /// <summary>L'espace entre l'étiquette et la valeur (px) qui garde la ligne de base de la valeur à 2,77 mm sous celle de l'étiquette, quel que
    /// soit le corps de la valeur (Public Sans : ligne de base à 0,95 em du haut de la ligne, ligne de 1,175 em).</summary>
    public double DecalageValeur => 9.15 - 0.95 * Taille;
}

/// <summary>Une ligne de données : une valeur seule, ou deux côte à côte quand elles y tiennent (RAPPORT.md §127.6-A.5).
/// <paramref name="LargeurMm"/> : la place de la ligne, jusqu'au code de vérification ou jusqu'au cachet.</summary>
public sealed record LigneCarte(ChampCarte Premier, ChampCarte? Second = null, double LargeurMm = 34.0)
{
    public bool EstDouble => Second is not null;

    public bool EstSimple => Second is null;

    /// <summary>La largeur en pixels de la page, pour la vue.</summary>
    public double Largeur => LargeurMm * 96 / 25.4;
}

/// <summary>La carte d'identité scolaire d'un élève, une face, au format CR80 (RAPPORT.md §127.6-A, maquette
/// PLAN/carte-scolaire/maquette-carte-recommandee.png). Tout est déjà écrit et disposé : la vue ne fait que placer les textes. Une valeur absente
/// vaut null et sa ligne disparaît.</summary>
public sealed record DocumentCarteScolaire(
    IReadOnlyList<string> Drapeau,
    string Accent,
    string? Logo,
    string Initiales,
    string IntituleEtat,
    string? Devise,
    string Ministere,
    string? DirectionRegionale,
    string NomEcole,
    string? Coordonnees,
    string Titre,
    string AnneeScolaire,
    string? Photo,
    string Numero,
    IReadOnlyList<LigneCarte> Lignes,
    string Fonction,
    string? NomSignataire,
    string NomEleve,
    string IdentiteFichier,
    string? Signature = null,
    string? Cachet = null,
    string? Qr = null,
    string? CodeVerification = null)
{
    public bool AUnLogo => Logo is not null;
    public bool AUnePhoto => Photo is not null;

    /// <summary>Signature et cachet numériques (RAPPORT.md §127.5, lot 4), en data URI PNG ; null : la zone reste vide, à signer à la main.</summary>
    public bool AUneSignature => Signature is not null;
    public bool AUnCachet => Cachet is not null;

    /// <summary>QR de vérification (RAPPORT.md §127.7, lot 6), en data URI PNG, et le code imprimé dessous (« ABCD-EFGH ») ; null tant que le poste n'a
    /// pas reçu la clé de l'école : la zone reste vide.</summary>
    public bool AUnQr => Qr is not null;
}

/// <summary>La carte, ou le motif clair pour lequel elle ne peut pas être établie (donnée obligatoire manquante, nom trop long).
/// <see cref="RefusParametres"/> : le refus se corrige dans Paramètres › Identité (mentions officielles), et non dans la fiche de l'élève.</summary>
public sealed record ResultatCarteScolaire(DocumentCarteScolaire? Document, string? Refus, bool RefusParametres = false)
{
    public static ResultatCarteScolaire Etablie(DocumentCarteScolaire document) => new(document, null);

    public static ResultatCarteScolaire Refusee(string motif, bool parametres = false) => new(null, motif, parametres);
}

/// <summary>Ce qu'il faut pour écrire une carte : l'élève, la classe et l'année de son inscription, l'établissement, le numéro de la carte
/// (« CSB-0142 · 26 · 1 »), le téléphone du tuteur « contact d'urgence » et la photo du poste, s'ils existent.</summary>
public sealed record EntreeCarteScolaire(
    EleveApiDto Eleve,
    ClasseApiDto Classe,
    AnneeScolaireApiDto Annee,
    EtablissementApiDto Etablissement,
    string NumeroCarte,
    string? TelephoneUrgence,
    string? CheminPhoto,
    VisuelsCarte? Visuels = null);

/// <summary>La signature et le cachet de l'établissement (RAPPORT.md §127.5, lot 4), en data URI PNG ; chacun null s'il n'est pas déposé.</summary>
public sealed record VisuelsCarte(string? Signature, string? Cachet)
{
    public static readonly VisuelsCarte Aucun = new(null, null);

    /// <summary>« data:image/png;base64,… » d'une image PNG, ou null.</summary>
    public static string? DataUri(byte[]? png) => png is { Length: > 0 } ? $"data:image/png;base64,{Convert.ToBase64String(png)}" : null;
}

/// <summary>Une des six teintes de la carte (RAPPORT.md §127.6-B) : son code rangé dans l'établissement, son nom à l'écran, sa valeur.</summary>
public sealed record TeinteCarte(string Code, string Libelle, string Couleur);

/// <summary>Les six teintes d'accent de la carte, chacune à plus de 7:1 de contraste avec le blanc (vert et bleu nuit : ceux de la maquette).</summary>
public static class TeintesCarteScolaire
{
    public static readonly IReadOnlyList<TeinteCarte> Toutes =
    [
        new(CouleursCarteScolaire.Vert, "Vert", "#1F4D3A"),
        new(CouleursCarteScolaire.BleuNuit, "Bleu nuit", "#1D3557"),
        new(CouleursCarteScolaire.Bordeaux, "Bordeaux", "#7A1F35"),
        new(CouleursCarteScolaire.Terre, "Terre", "#7B4321"),
        new(CouleursCarteScolaire.Ardoise, "Ardoise", "#37474F"),
        new(CouleursCarteScolaire.Indigo, "Indigo", "#3B3B8C"),
    ];

    /// <summary>La teinte d'un code ; le vert pour un code absent ou inconnu.</summary>
    public static TeinteCarte Depuis(string? code) =>
        Toutes.FirstOrDefault(t => t.Code == CouleursCarteScolaire.Reconnaitre(code)) ?? Toutes[0];
}

/// <summary>
/// Écrit la carte d'identité scolaire d'un élève (RAPPORT.md §127.6-A et G) : fonction pure, sur le modèle de <see cref="ConstructeurDocumentBulletin"/>.
/// En-tête officiel d'après les mentions de l'établissement (ministère selon le type de la classe), « Classe » ou « Section », accords, lignes vides
/// retirées. Chaque valeur est mesurée d'après la chasse de Public Sans : un nom long est réduit jusqu'au corps minimal, puis passe sur deux lignes ;
/// s'il ne tient toujours pas, la carte est refusée plutôt que d'imprimer un nom coupé. Deux valeurs partagent une ligne seulement si elles y tiennent.
/// </summary>
public static partial class ConstructeurCarteScolaire
{
    /// <summary>Corps de la valeur et de l'étiquette (points) ; aucun texte de la carte n'est plus petit que <see cref="CorpsEtiquette"/>.</summary>
    public const double CorpsValeur = 6.9;
    public const double CorpsMinimal = 5.5;
    public const double CorpsEtiquette = 4.4;

    // Grille de la carte en millimètres (maquette) : la colonne des données part de 23,6 mm. Le nom et les prénoms vont jusqu'au code de
    // vérification (70,6 mm) ; les lignes suivantes s'arrêtent au cachet, à 58,5 mm (la maquette réduit « 2 novembre 2008 à Madarounfa » à
    // 6,55 pt pour cela). La seconde valeur d'une ligne double commence 17,5 mm plus loin.
    private const double LargeurHaut = 45.4;
    private const double LargeurBas = 34.9;
    private const double LargeurColonne = 16.5;
    private const double MillimetresParPoint = 25.4 / 72;
    private const double PasCorps = 0.05;

    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");
    private static readonly string[] MotsVides = ["de", "du", "des", "la", "le", "les", "l", "d", "et", "à", "au", "aux", "en"];

    public static ResultatCarteScolaire Construire(EntreeCarteScolaire entree)
    {
        var eleve = entree.Eleve;
        var etablissement = entree.Etablissement;
        var nom = eleve.Nom.Trim().ToUpper(Francais);
        var prenoms = Prenoms(eleve.Prenom);
        var nomEleve = NomEleve(eleve);

        if (EnteteEtablissementDocument.Texte(eleve.NumeroMatricule) is not { } matricule)
            return ResultatCarteScolaire.Refusee(
                $"{nomEleve} n'a pas de matricule : attribuez-lui un matricule dans sa fiche avant d'établir sa carte.");

        if (eleve.DateNaissance is not { } naissance)
            return ResultatCarteScolaire.Refusee($"La date de naissance de {nomEleve} manque : complétez sa fiche avant d'établir la carte.");

        var professionnel = entree.Classe.TypeEnseignement == TypeEnseignementApi.Professionnel;
        var general = EnteteEtablissementDocument.Texte(etablissement.MinistereGeneral);
        var pro = EnteteEtablissementDocument.Texte(etablissement.MinistereProfessionnel);
        var ministere = professionnel ? pro ?? general : general ?? pro;
        if (EnteteEtablissementDocument.Texte(etablissement.IntituleEtat) is not { } intitule || ministere is null)
            return ResultatCarteScolaire.Refusee("Les mentions officielles (État, ministère, direction régionale) ne sont pas renseignées : "
                                                 + "complétez-les dans Paramètres › Identité.", parametres: true);

        var dateNaissance = naissance.ToString("d MMMM yyyy", Francais);
        var lieu = EnteteEtablissementDocument.Texte(eleve.LieuNaissance);
        var feminin = string.Equals(eleve.Sexe?.Trim(), "F", StringComparison.OrdinalIgnoreCase);
        var masculin = string.Equals(eleve.Sexe?.Trim(), "M", StringComparison.OrdinalIgnoreCase);
        var etiquetteNaissance = feminin ? "Née le" : masculin ? "Né le" : "Né(e) le";

        string TropLong(string quoi) => $"{quoi} est trop long pour tenir sur la carte, même en petits caractères : abrégez-le dans sa fiche.";

        var champNom = ChampAjuste("Nom", nom, LargeurHaut, gras: true);
        if (champNom is null) return ResultatCarteScolaire.Refusee(TropLong($"Le nom de {nomEleve}"));

        var champPrenoms = ChampAjuste("Prénoms", prenoms, LargeurHaut);
        if (champPrenoms is null) return ResultatCarteScolaire.Refusee(TropLong($"Le prénom de {nomEleve}"));

        var champNaissance = ChampAjuste(etiquetteNaissance, lieu is null ? dateNaissance : $"{dateNaissance} à {lieu}", LargeurBas);
        if (champNaissance is null) return ResultatCarteScolaire.Refusee(TropLong($"Le lieu de naissance de {nomEleve}"));

        var etiquetteClasse = professionnel ? "Section" : "Classe";
        var nomClasse = entree.Classe.Nom.Trim();
        var bas = new List<(string Etiquette, string Valeur, bool Ordinal, string Refus)>
        {
            (etiquetteClasse, nomClasse, true,
                $"Le nom de la classe « {nomClasse} » est trop long pour tenir sur la carte, même en petits caractères : raccourcissez-le dans la fiche de la classe."),
            ("Matricule", matricule, false, TropLong($"Le matricule de {nomEleve}")),
        };
        if (EnteteEtablissementDocument.Texte(entree.TelephoneUrgence) is { } urgence)
            bas.Add(("Contact d'urgence", urgence, false, TropLong($"Le contact d'urgence de {nomEleve}")));

        var lignes = new List<LigneCarte>
        {
            new(champNom, LargeurMm: LargeurHaut), new(champPrenoms, LargeurMm: LargeurHaut), new(champNaissance, LargeurMm: LargeurBas),
        };
        for (var i = 0; i < bas.Count; i++)
        {
            var (etiquette, valeur, ordinal, refus) = bas[i];
            if (i + 1 < bas.Count && Tient(valeur, LargeurColonne) && Tient(bas[i + 1].Valeur, LargeurColonne))
            {
                var suivant = bas[i + 1];
                lignes.Add(new LigneCarte(Champ(etiquette, valeur, ordinal: ordinal), Champ(suivant.Etiquette, suivant.Valeur, ordinal: suivant.Ordinal),
                    LargeurBas));
                i++;
                continue;
            }

            if (ChampAjuste(etiquette, valeur, LargeurBas, ordinal: ordinal) is not { } seul) return ResultatCarteScolaire.Refusee(refus);
            lignes.Add(new LigneCarte(seul, LargeurMm: LargeurBas));
        }

        var accent = TeintesCarteScolaire.Depuis(etablissement.CouleurCarte).Couleur;
        var drapeau = (etablissement.CouleursDrapeau ?? string.Empty)
            .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(c => CouleurHexa().IsMatch(c))
            .Select(c => c.ToUpperInvariant())
            .ToList();
        var ville = EnteteEtablissementDocument.Texte(etablissement.Ville);
        var telephone = EnteteEtablissementDocument.Texte(etablissement.Telephone) is { } tel ? $"Tél. {tel}" : null;
        var coordonnees = string.Join("  ·  ", new[] { ville, telephone }.Where(t => t is not null));

        return ResultatCarteScolaire.Etablie(new DocumentCarteScolaire(
            drapeau.Count > 0 ? drapeau : [accent],
            accent,
            EnteteEtablissementDocument.Texte(etablissement.LogoUrl),
            Initiales(etablissement.Nom),
            intitule.ToUpper(Francais),
            EnteteEtablissementDocument.Texte(etablissement.DeviseNationale),
            ministere,
            EnteteEtablissementDocument.Texte(etablissement.DirectionRegionale),
            etablissement.Nom.Trim().ToUpper(Francais),
            coordonnees.Length > 0 ? coordonnees : null,
            "CARTE D'IDENTITÉ SCOLAIRE",
            AnneeScolaire(entree.Annee.Libelle),
            EnteteEtablissementDocument.Texte(entree.CheminPhoto),
            $"N° {entree.NumeroCarte.Trim()}",
            lignes,
            Fonction(etablissement.FonctionSignataire),
            EnteteEtablissementDocument.Texte(etablissement.NomSignataire),
            nomEleve,
            $"{nom} {prenoms}",
            // Signature et cachet numériques seulement si l'école les a choisis ; sinon la zone vide, signée et tamponnée à la main (§127.5).
            etablissement.SignatureNumeriqueCarte ? entree.Visuels?.Signature : null,
            etablissement.SignatureNumeriqueCarte ? entree.Visuels?.Cachet : null,
            QrCarteScolaire.DataUri(etablissement.CleVerificationCarte, entree.NumeroCarte),
            string.IsNullOrEmpty(etablissement.CleVerificationCarte)
                ? null
                : CodeVerificationCarte.Afficher(CodeVerificationCarte.Calculer(etablissement.CleVerificationCarte, entree.NumeroCarte))));
    }

    /// <summary>« Aïchatou MAHAMADOU IBRAHIM » : le nom de l'élève tel que la carte et ses messages l'écrivent.</summary>
    public static string NomEleve(EleveApiDto eleve) => $"{Prenoms(eleve.Prenom)} {eleve.Nom.Trim().ToUpper(Francais)}";

    /// <summary>« carte-scolaire-mahamadou-ibrahim-aichatou-2026-2027.pdf » : le nom de famille d'abord, comme les autres exports.</summary>
    public static string NomFichier(DocumentCarteScolaire carte, string extension) =>
        ExportDocuments.NommerFichier($"carte scolaire {carte.IdentiteFichier} {carte.AnneeScolaire}", extension);

    private static ChampCarte Champ(string etiquette, string valeur, double corps = CorpsValeur, bool gras = false, bool ordinal = false) =>
        new(etiquette, ordinal ? AvecExposant(valeur) : new TexteExposant(valeur), corps, gras);

    /// <summary>La valeur au plus grand corps où elle tient sur une ligne, sinon sur deux lignes ; null si elle ne tient pas même ainsi.</summary>
    private static ChampCarte? ChampAjuste(string etiquette, string valeur, double largeur, bool gras = false, bool ordinal = false)
    {
        for (var corps = CorpsValeur; corps >= CorpsMinimal - 1e-9; corps -= PasCorps)
        {
            if (LargeurMm(valeur, corps, gras) <= largeur) return Champ(etiquette, valeur, Math.Round(corps, 2), gras, ordinal);
        }

        var mots = valeur.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var corps = CorpsValeur; corps >= CorpsMinimal - 1e-9; corps -= PasCorps)
        {
            var meilleure = Enumerable.Range(1, Math.Max(0, mots.Length - 1))
                .Select(i => string.Join(' ', mots[..i]) + "\n" + string.Join(' ', mots[i..]))
                .MinBy(deux => LargeurMm(deux, corps, gras));
            if (meilleure is not null && LargeurMm(meilleure, corps, gras) <= largeur)
                return Champ(etiquette, meilleure, Math.Round(corps, 2), gras, ordinal);
        }

        return null;
    }

    private static bool Tient(string valeur, double largeur) => LargeurMm(valeur, CorpsValeur, gras: false) <= largeur;

    /// <summary>Largeur de la plus longue ligne, en millimètres : exacte, puisque la carte est dessinée sans crénage (<see cref="ChassePublicSans"/>) ;
    /// les valeurs sont en demi-gras, le nom en gras. La vue réduit encore le texte, sans jamais le couper, s'il dépassait malgré tout.</summary>
    private static double LargeurMm(string texte, double corps, bool gras) =>
        texte.Split('\n').Max(ligne => ChassePublicSans.LargeurEm(ligne, gras)) * corps * MillimetresParPoint;

    /// <summary>« 4e B » : le numéro de niveau en tête du nom de la classe porte son exposant (« 4ᵉ B » ; la police n'a pas le caractère « ᵉ »).</summary>
    private static TexteExposant AvecExposant(string valeur)
    {
        var m = NiveauOrdinal().Match(valeur);
        return m.Success ? new TexteExposant(string.Empty, m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value) : new TexteExposant(valeur);
    }

    /// <summary>Les prénoms tels que saisis ; saisis tout en majuscules, ils s'écrivent en minuscules accentuées pour ne jamais se confondre avec le nom.</summary>
    private static string Prenoms(string prenom)
    {
        var texte = prenom.Trim();
        if (texte.Any(char.IsLower)) return texte;

        var resultat = new StringBuilder(texte.Length);
        var debutDeMot = true;
        foreach (var c in texte.ToLower(Francais))
        {
            resultat.Append(debutDeMot ? char.ToUpper(c, Francais) : c);
            debutDeMot = c is ' ' or '-' or '\'' or '’';
        }

        return resultat.ToString();
    }

    /// <summary>« CSB » pour « Complexe Scolaire Babari » : la première lettre des trois premiers mots, articles et prépositions exclus.</summary>
    private static string Initiales(string nomEcole)
    {
        var lettres = nomEcole.Split([' ', '-', '\'', '’'], StringSplitOptions.RemoveEmptyEntries)
            .Where(mot => !MotsVides.Contains(mot.ToLower(Francais)) && char.IsLetterOrDigit(mot[0]))
            .Take(3)
            .Select(mot => char.ToUpper(mot[0], Francais));
        return string.Concat(lettres);
    }

    /// <summary>« 2026-2027 » s'écrit « 2026 – 2027 », comme sur la maquette ; un autre libellé reste tel quel.</summary>
    private static string AnneeScolaire(string libelle)
    {
        var m = AnneesDebutFin().Match(libelle.Trim());
        return m.Success ? $"{m.Groups[1].Value} – {m.Groups[2].Value}" : libelle.Trim();
    }

    /// <summary>« Le Directeur » pour « Directeur », « La Directrice » pour « Directrice » ; une fonction qui a déjà son article reste telle quelle.</summary>
    private static string Fonction(string? fonction)
    {
        if (EnteteEtablissementDocument.Texte(fonction) is not { } texte) return "Le Chef d'établissement";
        if (texte.StartsWith("le ", StringComparison.OrdinalIgnoreCase) || texte.StartsWith("la ", StringComparison.OrdinalIgnoreCase)
            || texte.StartsWith("l'", StringComparison.OrdinalIgnoreCase) || texte.StartsWith("l’", StringComparison.OrdinalIgnoreCase))
        {
            return texte;
        }

        var premierMot = texte.Split(' ')[0].ToLower(Francais);
        var feminin = premierMot.EndsWith("rice", StringComparison.Ordinal) || premierMot.EndsWith("esse", StringComparison.Ordinal)
                      || premierMot.EndsWith("eure", StringComparison.Ordinal);
        return $"{(feminin ? "La" : "Le")} {texte}";
    }

    [GeneratedRegex(@"^(\d+)(ère|ème|eme|er|re|nde|nd|de|e)(?=\s|$)(.*)$", RegexOptions.Singleline)]
    private static partial Regex NiveauOrdinal();

    [GeneratedRegex(@"^(\d{4})\s*[-–/]\s*(\d{4})$")]
    private static partial Regex AnneesDebutFin();

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex CouleurHexa();
}
