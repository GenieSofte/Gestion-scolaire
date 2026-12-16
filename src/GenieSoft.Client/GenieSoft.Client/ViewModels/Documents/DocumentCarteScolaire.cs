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
    string? CodeVerification = null,
    bool LogoEnFiligrane = true,
    TaillesEnteteCarte? Entete = null)
{
    /// <summary>Corps (px) de chaque ligne de l'en-tête, déjà réduits pour tenir dans la colonne centrale (§208).</summary>
    public TaillesEnteteCarte TaillesEntete => Entete ?? TaillesEnteteCarte.Nominales;

    /// <summary>Le logo toujours en haut à gauche (exigence de l'école, 2026-12-16), et en plus en filigrane au centre si l'école le choisit ; sans
    /// logo, la pastille aux initiales tient sa place.</summary>
    public bool AUnLogoEnTete => Logo is not null;
    public bool AUnFiligrane => Logo is not null && LogoEnFiligrane;
    public bool AUnePastille => Logo is null;

    /// <summary>Le texte du bandeau et de la pastille (blanc ou encre), l'accent des petits textes sur le blanc, et les filets clairs.</summary>
    public string TexteSurAccent => ContrasteCarte.TexteSur(Accent);
    public string AccentTexte => ContrasteCarte.AccentLisible(Accent);
    public string Secondaire => ContrasteCarte.Secondaire(Accent);

    public bool AUnLogo => Logo is not null;
    public bool AUnePhoto => Photo is not null;

    /// <summary>Signature et cachet numériques (RAPPORT.md §127.5, lot 4), en data URI PNG ; null : la zone reste vide, à signer à la main.</summary>
    public bool AUneSignature => Signature is not null;
    public bool AUnCachet => Cachet is not null;

    /// <summary>QR de vérification (RAPPORT.md §127.7, lot 6), en data URI PNG, et le code imprimé dessous (« K7M2-QX9P ») : le lien de la page de
    /// vérification (§231), ou l'ancien QR « GSC1 » ; null sans code ni clé de l'école : la zone reste vide.</summary>
    public bool AUnQr => Qr is not null;
}

/// <summary>Corps en pixels des six lignes de l'en-tête : État, devise, ministère, direction régionale, école, coordonnées.</summary>
public sealed record TaillesEnteteCarte(double Intitule, double Devise, double Ministere, double Direction, double Ecole, double Coordonnees)
{
    public static readonly TaillesEnteteCarte Nominales = new(9.2, 5.6, 6.97, 7.07, 8.84, 6);
}

/// <summary>La carte, ou le motif clair pour lequel elle ne peut pas être établie (donnée obligatoire manquante, nom trop long).
/// <see cref="RefusParametres"/> : le refus se corrige dans Paramètres › Identité (mentions officielles), et non dans la fiche de l'élève.</summary>
public sealed record ResultatCarteScolaire(DocumentCarteScolaire? Document, string? Refus, bool RefusParametres = false)
{
    public static ResultatCarteScolaire Etablie(DocumentCarteScolaire document) => new(document, null);

    public static ResultatCarteScolaire Refusee(string motif, bool parametres = false) => new(null, motif, parametres);
}

/// <summary>Ce qu'il faut pour écrire une carte : l'élève, la classe et l'année de son inscription, l'établissement, le numéro de la carte
/// (« CSB-0142-26-1 ») et la photo du poste, si elle existe. Aucun téléphone de parent : retiré à la demande de l'école le 2026-12-16 (RAPPORT.md
/// §230 ; une carte perdue ne doit pas donner à un inconnu le numéro du parent, le contact de l'école est déjà dans l'en-tête).</summary>
public sealed record EntreeCarteScolaire(
    EleveApiDto Eleve,
    ClasseApiDto Classe,
    AnneeScolaireApiDto Annee,
    EtablissementApiDto Etablissement,
    string NumeroCarte,
    string? CheminPhoto,
    VisuelsCarte? Visuels = null,
    // Code court de la carte (« K7M2QX9P », RAPPORT.md §231) ; null pour une carte d'avant, qui garde son QR « GSC1 ».
    string? CodeCarte = null);

/// <summary>La signature et le cachet de l'établissement (RAPPORT.md §127.5, lot 4), en data URI PNG ; chacun null s'il n'est pas déposé.</summary>
public sealed record VisuelsCarte(string? Signature, string? Cachet)
{
    public static readonly VisuelsCarte Aucun = new(null, null);

    /// <summary>« data:image/png;base64,… » d'une image PNG, ou null.</summary>
    public static string? DataUri(byte[]? png) => png is { Length: > 0 } ? $"data:image/png;base64,{Convert.ToBase64String(png)}" : null;
}

/// <summary>Une teinte conseillée de la carte (RAPPORT.md §127.6-B, §230) : son code rangé dans l'établissement, son nom à l'écran, sa valeur.</summary>
public sealed record TeinteCarte(string Code, string Libelle, string Couleur);

/// <summary>Les douze teintes conseillées de la carte (§230, recommandation validée le 2026-12-16) : les six d'origine sous leur nom (« vert »…, vert
/// et bleu nuit : ceux de la maquette), et six autres rangées en « #RRGGBB » comme une couleur libre, donc sans rien changer au serveur. Sur une
/// teinte claire (orange, or), le bandeau passe en texte foncé et les petits textes sont foncés juste assez (<see cref="ContrasteCarte"/>).</summary>
public static class TeintesCarteScolaire
{
    public static readonly IReadOnlyList<TeinteCarte> Toutes =
    [
        new(CouleursCarteScolaire.Vert, "Vert", "#1F4D3A"),
        new("#0F5E6B", "Pétrole", "#0F5E6B"),
        new("#1F4FA3", "Bleu roi", "#1F4FA3"),
        new(CouleursCarteScolaire.BleuNuit, "Bleu nuit", "#1D3557"),
        new(CouleursCarteScolaire.Indigo, "Indigo", "#3B3B8C"),
        new("#6B3FA0", "Violet", "#6B3FA0"),
        new(CouleursCarteScolaire.Bordeaux, "Bordeaux", "#7A1F35"),
        new("#B3261E", "Rouge", "#B3261E"),
        new("#E06A1B", "Orange", "#E06A1B"),
        new("#F2B705", "Or", "#F2B705"),
        new(CouleursCarteScolaire.Terre, "Terre", "#7B4321"),
        new(CouleursCarteScolaire.Ardoise, "Ardoise", "#37474F"),
    ];

    /// <summary>La teinte d'un code : une des douze, une couleur libre « #RRGGBB » (« Personnalisée »), ou le vert pour un code absent ou inconnu.</summary>
    public static TeinteCarte Depuis(string? code) =>
        CouleursCarteScolaire.Reconnaitre(code) is { } reconnu
            ? Toutes.FirstOrDefault(t => t.Code == reconnu) ?? new TeinteCarte(reconnu, "Personnalisée", reconnu)
            : Toutes[0];
}

/// <summary>Les couleurs dérivées de la teinte de l'école (contraste WCAG) : le texte posé sur le bandeau (blanc ou encre, le plus lisible), l'accent
/// des petits textes sur fond blanc (foncé jusqu'à 4,5:1 si la teinte est trop claire) et une teinte secondaire très claire pour les filets.</summary>
public static class ContrasteCarte
{
    public const string Blanc = "#FFFFFF";
    public const string Encre = "#181F1C";
    private const double ContrasteTexte = 4.5;

    public static string TexteSur(string fond) => Contraste(Blanc, fond) >= Contraste(Encre, fond) ? Blanc : Encre;

    /// <summary>La teinte elle-même si elle se lit sur le blanc, sinon la même teinte assombrie juste assez (jamais du noir pur d'emblée).</summary>
    public static string AccentLisible(string couleur)
    {
        var (r, g, b) = Lire(couleur);
        for (var i = 0; i < 100 && Contraste(Blanc, Ecrire(r, g, b)) < ContrasteTexte; i++) (r, g, b) = (r * 0.95, g * 0.95, b * 0.95);
        return Ecrire(r, g, b);
    }

    public static bool EstAjuste(string couleur) => !string.Equals(AccentLisible(couleur), Normaliser(couleur), StringComparison.OrdinalIgnoreCase);

    /// <summary>La teinte mêlée à 88 % de blanc : filets et cadres, jamais du texte.</summary>
    public static string Secondaire(string couleur)
    {
        var (r, g, b) = Lire(couleur);
        return Ecrire(r + (255 - r) * 0.88, g + (255 - g) * 0.88, b + (255 - b) * 0.88);
    }

    public static double Contraste(string a, string b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(string couleur)
    {
        var (r, g, b) = Lire(couleur);
        static double Canal(double c) => (c /= 255) <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        return 0.2126 * Canal(r) + 0.7152 * Canal(g) + 0.0722 * Canal(b);
    }

    private static string Normaliser(string couleur)
    {
        var (r, g, b) = Lire(couleur);
        return Ecrire(r, g, b);
    }

    private static (double R, double G, double B) Lire(string couleur)
    {
        var hex = couleur.TrimStart('#');
        return (Convert.ToInt32(hex[..2], 16), Convert.ToInt32(hex[2..4], 16), Convert.ToInt32(hex[4..6], 16));
    }

    private static string Ecrire(double r, double g, double b) =>
        $"#{(int)Math.Round(r):X2}{(int)Math.Round(g):X2}{(int)Math.Round(b):X2}";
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

    /// <summary>Corps le plus petit de la seconde valeur d'une paire (87 % du corps normal) : un peu réduite, comme « 2 novembre 2008 à Madarounfa » sur
    /// la maquette, elle garde sa paire sur une ligne au lieu d'en ajouter une qui ferait réduire tout le bloc à côté de la photo.</summary>
    public const double CorpsMinimalPaire = 6.0;

    // Grille de la carte en millimètres (maquette) : la colonne des données part de 23,6 mm. Le nom et les prénoms vont jusqu'au code de
    // vérification (70,6 mm) ; les lignes suivantes s'arrêtent à 58,5 mm, 1,15 mm avant le cachet (la maquette réduit « 2 novembre 2008 à
    // Madarounfa » à 6,55 pt pour cela). La seconde valeur d'une ligne double commence 17,5 mm plus loin.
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

        // §231 : sans matricule, la carte s'établit quand même ; son numéro est alors son code court.
        var matricule = EnteteEtablissementDocument.Texte(eleve.NumeroMatricule);

        if (eleve.DateNaissance is not { } naissance)
            return ResultatCarteScolaire.Refusee($"La date de naissance de {nomEleve} manque : complétez sa fiche avant d'établir la carte.");

        var professionnel = entree.Classe.TypeEnseignement == TypeEnseignementApi.Professionnel;
        var general = EnteteEtablissementDocument.Texte(etablissement.MinistereGeneral);
        var pro = EnteteEtablissementDocument.Texte(etablissement.MinistereProfessionnel);
        var ministere = professionnel ? pro ?? general : general ?? pro;
        if (EnteteEtablissementDocument.Texte(etablissement.IntituleEtat) is not { } intitule || ministere is null)
            return ResultatCarteScolaire.Refusee("Les mentions officielles (État, ministère, direction régionale) ne sont pas renseignées : "
                                                 + "complétez-les dans Paramètres › Identité.", parametres: true);

        // §208 : la date toujours en JJ/MM/AAAA ; le lieu : sa case, absente s'il est vide.
        var dateNaissance = naissance.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var lieu = EnteteEtablissementDocument.Texte(eleve.LieuNaissance);

        string TropLong(string quoi) => $"{quoi} est trop long pour tenir sur la carte, même en petits caractères : abrégez-le dans sa fiche.";

        var etiquetteClasse = professionnel ? "Section" : "Classe";
        var nomClasse = entree.Classe.Nom.Trim();
        (string Etiquette, string Valeur, bool Gras, bool Ordinal, string Refus)? Donnee(string etiquette, string? valeur, string refus,
            bool gras = false, bool ordinal = false) => valeur is null ? null : (etiquette, valeur, gras, ordinal, refus);

        // Les paires de la maquette (§208) : nom et prénoms, date et lieu de naissance, classe et matricule. Une paire partage sa ligne si les deux
        // valeurs y tiennent, sinon chacune prend la sienne ; une donnée absente disparaît.
        var paires = new[]
        {
            (Donnee("Nom", nom, TropLong($"Le nom de {nomEleve}"), gras: true), Donnee("Prénom(s)", prenoms, TropLong($"Le prénom de {nomEleve}"))),
            (Donnee("Date de naissance", dateNaissance, TropLong($"La date de naissance de {nomEleve}")),
                Donnee("Lieu de naissance", lieu, TropLong($"Le lieu de naissance de {nomEleve}"))),
            (Donnee(etiquetteClasse, nomClasse,
                $"Le nom de la classe « {nomClasse} » est trop long pour tenir sur la carte, même en petits caractères : raccourcissez-le dans la fiche de la classe.",
                ordinal: true), Donnee("Matricule", matricule, TropLong($"Le matricule de {nomEleve}"))),
        };

        // Les deux premières lignes vont jusqu'au code de vérification, les suivantes s'arrêtent au cachet.
        var lignes = new List<LigneCarte>();
        foreach (var (premier, second) in paires)
        {
            if (premier is { } a && second is { } b)
            {
                var largeur = lignes.Count < 2 ? LargeurHaut : LargeurBas;
                if (TientEn(a.Valeur, LargeurColonne, a.Gras) && CorpsEnPaire(b.Valeur, largeur - LargeurColonne - 1, b.Gras) is { } corps)
                {
                    lignes.Add(new LigneCarte(Champ(a.Etiquette, a.Valeur, gras: a.Gras, ordinal: a.Ordinal),
                        Champ(b.Etiquette, b.Valeur, corps, b.Gras, b.Ordinal), largeur));
                    continue;
                }
            }

            foreach (var seule in new[] { premier, second })
            {
                if (seule is not { } d) continue;
                var largeur = lignes.Count < 2 ? LargeurHaut : LargeurBas;
                if (ChampAjuste(d.Etiquette, d.Valeur, largeur, d.Gras, d.Ordinal) is not { } champ) return ResultatCarteScolaire.Refusee(d.Refus);
                lignes.Add(new LigneCarte(champ, LargeurMm: largeur));
            }
        }

        var accent = TeintesCarteScolaire.Depuis(etablissement.CouleurCarte).Couleur;
        var ville = EnteteEtablissementDocument.Texte(etablissement.Ville);
        var telephone = EnteteEtablissementDocument.Texte(etablissement.Telephone) is { } tel ? $"Tél. {tel}" : null;
        var coordonnees = string.Join(" | ", new[] { ville, telephone }.Where(t => t is not null));

        // §231 : le QR porte le lien de vérification dès que la carte a son code court et que le poste a reçu le code de l'école ; sinon l'ancien
        // QR « GSC1 » (cartes d'avant, ou poste pas encore synchronisé), vérifiable dans le logiciel seulement.
        var numeroCarte = entree.NumeroCarte.Trim();
        var codeCarte = EnteteEtablissementDocument.Texte(entree.CodeCarte);
        var lien = codeCarte is not null && EnteteEtablissementDocument.Texte(etablissement.CodeEcoleCarte) is { } codeEcole
            ? CodeVerificationCarte.Lien(codeEcole, codeCarte)
            : null;
        var cle = etablissement.CleVerificationCarte;

        return ResultatCarteScolaire.Etablie(new DocumentCarteScolaire(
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
            // Sans matricule, le numéro est le code, déjà imprimé sous le QR : pas de « N° » sous la photo.
            numeroCarte == codeCarte ? string.Empty : $"N° {numeroCarte}",
            lignes,
            Fonction(etablissement.FonctionSignataire),
            EnteteEtablissementDocument.Texte(etablissement.NomSignataire),
            nomEleve,
            $"{nom} {prenoms}",
            // Signature et cachet numériques seulement si l'école les a choisis ; sinon la zone vide, signée et tamponnée à la main (§127.5).
            etablissement.SignatureNumeriqueCarte ? entree.Visuels?.Signature : null,
            etablissement.SignatureNumeriqueCarte ? entree.Visuels?.Cachet : null,
            lien is not null ? QrCarteScolaire.DataUri(lien) : QrCarteScolaire.DataUri(cle, numeroCarte),
            lien is not null ? CodeVerificationCarte.Afficher(codeCarte!)
                : string.IsNullOrEmpty(cle) ? null : CodeVerificationCarte.Afficher(CodeVerificationCarte.Calculer(cle, numeroCarte)),
            !etablissement.LogoCarteEnTete,
            TaillesEntete(intitule.ToUpper(Francais), EnteteEtablissementDocument.Texte(etablissement.DeviseNationale), ministere,
                EnteteEtablissementDocument.Texte(etablissement.DirectionRegionale), etablissement.Nom.Trim().ToUpper(Francais),
                coordonnees.Length > 0 ? coordonnees : null)));
    }

    /// <summary>Largeur de la colonne centrale de l'en-tête (px) : la carte moins deux colonnes égales de 52 px (logo à gauche, vide à droite), pour
    /// un en-tête toujours centré sur la carte (§208).</summary>
    public const double LargeurEntete = 219.5;

    /// <summary>Chaque ligne de l'en-tête à son corps nominal, réduit jusqu'à 80 % (jamais sous 4 pt) pour tenir sur une ligne ; au-delà, la vue la
    /// fait passer à la ligne à ce corps minimal.</summary>
    private static TaillesEnteteCarte TaillesEntete(string intitule, string? devise, string ministere, string? direction, string ecole, string? coordonnees)
    {
        var n = TaillesEnteteCarte.Nominales;
        return new TaillesEnteteCarte(
            Ajuster(intitule, n.Intitule, gras: true), Ajuster(devise, n.Devise, gras: false), Ajuster(ministere, n.Ministere, gras: false),
            Ajuster(direction, n.Direction, gras: false), Ajuster(ecole, n.Ecole, gras: true), Ajuster(coordonnees, n.Coordonnees, gras: false));

        // 3 % de marge : espacement des lettres de l'État et du nom de l'école.
        static double Ajuster(string? texte, double nominal, bool gras)
        {
            if (texte is null) return nominal;
            var minimum = Math.Max(nominal * 0.8, 4 * 96 / 72.0);
            for (var taille = nominal; taille > minimum; taille -= 0.05)
                if (ChassePublicSans.LargeurEm(texte, gras) * taille * 1.03 <= LargeurEntete) return Math.Round(taille, 2);
            return Math.Round(minimum, 2);
        }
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

    private static bool TientEn(string valeur, double largeur, bool gras) => !valeur.Contains('\n') && LargeurMm(valeur, CorpsValeur, gras) <= largeur;

    /// <summary>Le plus grand corps, de <see cref="CorpsValeur"/> à <see cref="CorpsMinimalPaire"/>, où la seconde valeur d'une paire tient sur une
    /// ligne ; null : elle prend sa propre ligne.</summary>
    private static double? CorpsEnPaire(string valeur, double largeur, bool gras)
    {
        if (valeur.Contains('\n')) return null;
        for (var corps = CorpsValeur; corps >= CorpsMinimalPaire - 1e-9; corps -= PasCorps)
        {
            if (LargeurMm(valeur, corps, gras) <= largeur) return Math.Round(corps, 2);
        }

        return null;
    }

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
}
