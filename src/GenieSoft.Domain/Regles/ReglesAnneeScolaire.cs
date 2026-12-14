using System.Globalization;
using System.Text.RegularExpressions;

namespace GenieSoft.Domain.Regles;

/// <summary>Année scolaire telle que la règle la connaît (une ligne de la liste affichée).</summary>
public sealed record AnneeExistante(Guid Id, string Libelle, DateTime DateDebut, DateTime DateFin);

/// <summary>Période de notation déjà rattachée à une année (sert à refuser de réduire l'année sous ses périodes).</summary>
public sealed record PeriodeExistante(Guid Id, string Nom, DateTime DateDebut, DateTime DateFin);

/// <summary>Règles de création et de modification d'une année scolaire (RAPPORT.md §96, Phase 1) : libellé non vide, propre et
/// unique, dates cohérentes, durée plausible, AUCUN chevauchement avec une autre année, et une année modifiée ne laisse aucune
/// de ses périodes dépasser. Mêmes règles dans l'interface, le service local hors ligne, les handlers serveur et la synchronisation poussée.</summary>
public static class ReglesAnneeScolaire
{
    public const string ChampLibelle = "Libelle";
    public const string ChampDateDebut = "DateDebut";
    public const string ChampDateFin = "DateFin";

    public const int LongueurLibelleMax = 50;

    /// <summary>Bornes de plausibilité d'une date saisie (une faute de frappe sur l'année — « 2062 » pour « 2026 » — est ainsi attrapée).</summary>
    public static readonly DateTime DateMin = new(2000, 1, 1);

    public static readonly DateTime DateMax = new(2100, 12, 31);

    private const int DureeMinJours = 28;
    private const int DureeMaxJours = 548; // ≈ 18 mois
    private const double MoisInhabituelsMin = 8;
    private const double MoisInhabituelsMax = 12.5;

    private static readonly Regex LibelleAnnees = new(@"^(\d{4})\s*[-–/]\s*(\d{4})$", RegexOptions.Compiled);

    /// <summary>Libellé proposé d'après les dates (« 2026-2027 » ; « 2026 » pour une année civile).</summary>
    public static string SuggererLibelle(DateTime debut, DateTime fin)
    {
        var d = DatesCalendaires.Normaliser(debut);
        var f = DatesCalendaires.Normaliser(fin);
        return d.Year == f.Year ? d.Year.ToString(CultureInfo.InvariantCulture) : $"{d.Year}-{f.Year}";
    }

    /// <summary>Dates proposées pour une nouvelle année : la plus récente décalée d'un an (2026-2027 → 2027-2028). Aucune année : null.</summary>
    public static (DateTime Debut, DateTime Fin)? Suivante(IEnumerable<AnneeExistante> existantes) =>
        existantes.OrderByDescending(a => DatesCalendaires.Normaliser(a.DateDebut)).FirstOrDefault() is { } derniere
            ? (DatesCalendaires.Normaliser(derniere.DateDebut).AddYears(1), DatesCalendaires.Normaliser(derniere.DateFin).AddYears(1))
            : null;

    /// <summary>Les années non archivées d'une école, telles que la règle les compare.</summary>
    public static List<AnneeExistante> Existantes(IEnumerable<Entities.AnneeScolaire> annees) =>
        annees.Where(a => !a.EstSupprime).Select(a => new AnneeExistante(a.Id, a.Libelle, a.DateDebut, a.DateFin)).ToList();

    /// <summary>Message si la nouvelle année serait une 2e année en préparation ; null sinon.</summary>
    public static string? RefusPreparation(DateTime debut, DateTime fin, IReadOnlyCollection<AnneeExistante> existantes, DateTime aujourdHui)
    {
        var nouvelle = new AnneeDatee(Guid.NewGuid(), debut, fin);
        var toutes = existantes.Select(a => new AnneeDatee(a.Id, a.DateDebut, a.DateFin)).Append(nouvelle).ToList();
        if (ReglesStatutAnnee.Calculer(nouvelle.Id, toutes, aujourdHui) != Enums.StatutAnneeScolaire.EnPreparation) return null;
        var enPreparation = existantes.FirstOrDefault(a => ReglesStatutAnnee.Calculer(a.Id, toutes, aujourdHui) == Enums.StatutAnneeScolaire.EnPreparation);
        if (enPreparation is null) return null;
        var enCours = existantes.FirstOrDefault(a => ReglesStatutAnnee.Calculer(a.Id, toutes, aujourdHui) == Enums.StatutAnneeScolaire.EnCours);
        var quand = enCours is null ? string.Empty : $" Vous pourrez préparer la suivante à partir du {Formater(DatesCalendaires.Normaliser(enCours.DateFin).AddDays(1))}.";
        return $"L'année {TexteNormalise.Nettoyer(enPreparation.Libelle)} est déjà en préparation : une seule année se prépare à la fois.{quand}";
    }

    public static string Formater(DateTime jour) => DatesCalendaires.Normaliser(jour).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static ResultatValidation Valider(
        string? libelle, DateTime? dateDebut, DateTime? dateFin,
        IEnumerable<AnneeExistante> existantes, Guid? ignorerId = null, IEnumerable<PeriodeExistante>? periodesDeLAnnee = null,
        DateTime? aujourdHui = null)
    {
        var resultat = new ResultatValidation();
        var autres = existantes.Where(a => a.Id != ignorerId).ToList();

        // ---- Libellé ----
        var propre = TexteNormalise.Nettoyer(libelle);
        if (propre.Length == 0)
        {
            resultat.AjouterErreur(ChampLibelle, "Le libellé est obligatoire (ex. « 2027-2028 »).");
        }
        else if (propre.Length > LongueurLibelleMax)
        {
            resultat.AjouterErreur(ChampLibelle, $"Le libellé ne peut pas dépasser {LongueurLibelleMax} caractères.");
        }
        else if (TexteNormalise.ContientCaracteresInterdits(propre))
        {
            resultat.AjouterErreur(ChampLibelle, "Le libellé contient des caractères non autorisés. Utilisez des lettres, des chiffres et des tirets.");
        }
        else
        {
            var cle = TexteNormalise.Cle(propre);
            var doublon = autres.FirstOrDefault(a => TexteNormalise.Cle(a.Libelle) == cle);
            if (doublon is not null)
            {
                resultat.AjouterErreur(ChampLibelle, $"Une année nommée {TexteNormalise.Nettoyer(doublon.Libelle)} existe déjà.");
            }
        }

        // ---- Dates ----
        DateTime? debut = dateDebut is { } d0 ? DatesCalendaires.Normaliser(d0) : null;
        DateTime? fin = dateFin is { } f0 ? DatesCalendaires.Normaliser(f0) : null;

        if (debut is null)
        {
            resultat.AjouterErreur(ChampDateDebut, "La date de début est obligatoire.");
        }
        else if (debut < DateMin || debut > DateMax)
        {
            resultat.AjouterErreur(ChampDateDebut, $"La date de début doit se situer entre {DateMin.Year} et {DateMax.Year}.");
        }

        if (fin is null)
        {
            resultat.AjouterErreur(ChampDateFin, "La date de fin est obligatoire.");
        }
        else if (fin < DateMin || fin > DateMax)
        {
            resultat.AjouterErreur(ChampDateFin, $"La date de fin doit se situer entre {DateMin.Year} et {DateMax.Year}.");
        }
        else if (debut is not null && fin <= debut)
        {
            resultat.AjouterErreur(ChampDateFin, "La date de fin doit être postérieure à la date de début.");
        }

        if (debut is { } dd && fin is { } ff && resultat.Erreur(ChampDateDebut) is null && resultat.Erreur(ChampDateFin) is null)
        {
            var jours = (ff - dd).TotalDays;
            if (jours < DureeMinJours)
            {
                resultat.AjouterErreur(ChampDateFin, "Une année scolaire dure au moins un mois : vérifiez les dates.");
            }
            else if (jours > DureeMaxJours)
            {
                resultat.AjouterErreur(ChampDateFin, "Une année scolaire ne peut pas dépasser 18 mois : vérifiez les dates.");
            }
            else
            {
                var mois = jours / 30.44;
                if (mois < MoisInhabituelsMin || mois > MoisInhabituelsMax)
                {
                    resultat.AjouterAvertissement(ChampDateFin,
                        $"Cette année dure environ {Math.Round(mois):0} mois, ce qui est inhabituel (8 à 12 mois). Vérifiez les dates.");
                }
            }

            var chevauchee = autres
                .Select(a => (Annee: a, Debut: DatesCalendaires.Normaliser(a.DateDebut), Fin: DatesCalendaires.Normaliser(a.DateFin)))
                .OrderBy(a => a.Debut)
                .FirstOrDefault(a => dd <= a.Fin && a.Debut <= ff);
            if (chevauchee.Annee is not null && resultat.Erreur(ChampDateFin) is null)
            {
                resultat.AjouterErreur(ChampDateFin,
                    $"Ces dates chevauchent celles de l'année {TexteNormalise.Nettoyer(chevauchee.Annee.Libelle)} " +
                    $"({Formater(chevauchee.Debut)} – {Formater(chevauchee.Fin)}). Corrigez les dates.");
            }

            // Libellé de la forme « AAAA-AAAA » : doit correspondre aux dates (avertissement, jamais bloquant : les écoles
            // nomment parfois leurs années autrement).
            var correspondance = LibelleAnnees.Match(propre);
            if (correspondance.Success && resultat.Erreur(ChampLibelle) is null
                && (int.Parse(correspondance.Groups[1].Value, CultureInfo.InvariantCulture) != dd.Year
                    || int.Parse(correspondance.Groups[2].Value, CultureInfo.InvariantCulture) != ff.Year))
            {
                resultat.AjouterAvertissement(ChampLibelle,
                    $"Le libellé {propre} ne correspond pas aux dates saisies ({dd.Year} → {ff.Year}). Vérifiez l'un ou l'autre.");
            }

            // Création : une seule année en préparation à la fois (RAPPORT §218). Seulement à la création, pour ne pas bloquer
            // la modification d'années déjà enregistrées avant cette règle.
            if (aujourdHui is { } jour && ignorerId is null && resultat.Erreur(ChampDateDebut) is null && resultat.Erreur(ChampDateFin) is null
                && RefusPreparation(dd, ff, autres, jour) is { } refusPreparation)
            {
                resultat.AjouterErreur(ChampDateDebut, refusPreparation);
            }

            // Modification : aucune période déjà créée ne doit sortir de l'année (RAPPORT.md §96.2, point 19).
            if (periodesDeLAnnee is not null)
            {
                foreach (var p in periodesDeLAnnee)
                {
                    var pd = DatesCalendaires.Normaliser(p.DateDebut);
                    var pf = DatesCalendaires.Normaliser(p.DateFin);
                    if (pd < dd && resultat.Erreur(ChampDateDebut) is null)
                    {
                        resultat.AjouterErreur(ChampDateDebut,
                            $"La période « {TexteNormalise.Nettoyer(p.Nom)} » ({Formater(pd)} – {Formater(pf)}) commencerait avant l'année. Modifiez d'abord cette période.");
                    }

                    if (pf > ff && resultat.Erreur(ChampDateFin) is null)
                    {
                        resultat.AjouterErreur(ChampDateFin,
                            $"La période « {TexteNormalise.Nettoyer(p.Nom)} » ({Formater(pd)} – {Formater(pf)}) dépasserait la fin de l'année. Modifiez d'abord cette période.");
                    }
                }
            }
        }

        return resultat;
    }
}
