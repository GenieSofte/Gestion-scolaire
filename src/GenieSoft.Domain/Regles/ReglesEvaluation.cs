namespace GenieSoft.Domain.Regles;

/// <summary>Règles d'une évaluation (RAPPORT.md §109, Phase 1, D1) : nom, barème, coefficient et date comprise dans la période. Fonctions pures : la MÊME règle sert à la modale « Ajouter une évaluation »
/// (message sous le champ), au service local hors ligne et au handler serveur. Avant, seuls le type, le nom et la date étaient contrôlés par la modale, et la date n'était jamais comparée à la période.</summary>
public static class ReglesEvaluation
{
    public const string ChampNom = "Nom";
    public const string ChampNoteMaximale = "NoteMaximale";
    public const string ChampCoefficient = "Coefficient";
    public const string ChampDate = "Date";

    public const string ChampMotif = "Motif";

    public const int LongueurNomMax = 150;
    public const int LongueurMotifMax = 250;
    public const decimal ValeurMax = 999.99m;

    /// <summary>Valide le motif d'annulation d'une évaluation (RAPPORT.md §114.6.3) : obligatoire, 250 caractères au plus.</summary>
    public static ResultatValidation ValiderMotifAnnulation(string? motif)
    {
        var resultat = new ResultatValidation();
        var propre = TexteNormalise.Nettoyer(motif);
        if (propre.Length == 0)
        {
            resultat.AjouterErreur(ChampMotif, "Le motif de l'annulation est obligatoire (ex. « sujet diffusé avant l'épreuve »).");
        }
        else if (propre.Length > LongueurMotifMax)
        {
            resultat.AjouterErreur(ChampMotif, $"Le motif ne peut pas dépasser {LongueurMotifMax} caractères.");
        }

        return resultat;
    }

    public const int LongueurMotifReouvertureMin = 10;

    /// <summary>Motif de réouverture d'une évaluation verrouillée (RAPPORT.md §162) : obligatoire et précis (10 à 250 caractères),
    /// car il reste au journal d'audit comme seule explication d'une note officielle corrigée.</summary>
    public static ResultatValidation ValiderMotifReouverture(string? motif)
    {
        var resultat = new ResultatValidation();
        var propre = TexteNormalise.Nettoyer(motif);
        if (propre.Length < LongueurMotifReouvertureMin)
            resultat.AjouterErreur(ChampMotif, "Expliquez la correction en une phrase (10 caractères au moins), ex. « Moussa : 8 saisi au lieu de 18 ».");
        else if (propre.Length > LongueurMotifMax)
            resultat.AjouterErreur(ChampMotif, $"Le motif ne peut pas dépasser {LongueurMotifMax} caractères.");
        return resultat;
    }

    /// <summary>Valide les champs d'une évaluation. <paramref name="debutPeriode"/> et <paramref name="finPeriode"/> bornent la date ; sans bornes (période inconnue), la date n'est contrôlée que si elle est fournie.</summary>
    public static ResultatValidation Valider(
        string? nom, decimal? noteMaximale, decimal? coefficient, DateTime? date, DateTime? debutPeriode, DateTime? finPeriode)
    {
        var resultat = new ResultatValidation();

        var propre = TexteNormalise.Nettoyer(nom);
        if (propre.Length == 0)
        {
            resultat.AjouterErreur(ChampNom, "Le nom de l'évaluation est obligatoire (ex. « Devoir 3 »).");
        }
        else if (propre.Length > LongueurNomMax)
        {
            resultat.AjouterErreur(ChampNom, $"Le nom ne peut pas dépasser {LongueurNomMax} caractères.");
        }

        if (noteMaximale is null)
        {
            resultat.AjouterErreur(ChampNoteMaximale, "Le barème est obligatoire (ex. 20).");
        }
        else if (noteMaximale <= 0 || noteMaximale > ValeurMax)
        {
            resultat.AjouterErreur(ChampNoteMaximale, $"Le barème doit être supérieur à 0 et ne peut pas dépasser {ReglesNote.FormaterNombre(ValeurMax)}.");
        }

        if (coefficient is null)
        {
            resultat.AjouterErreur(ChampCoefficient, "Le coefficient est obligatoire (ex. 1).");
        }
        else if (coefficient <= 0 || coefficient > ValeurMax)
        {
            resultat.AjouterErreur(ChampCoefficient, $"Le coefficient doit être supérieur à 0 et ne peut pas dépasser {ReglesNote.FormaterNombre(ValeurMax)}.");
        }

        if (date is null)
        {
            resultat.AjouterErreur(ChampDate, "La date de l'évaluation est obligatoire.");
        }
        else if (debutPeriode is { } debut && finPeriode is { } fin)
        {
            // La date de l'évaluation est un jour saisi tel quel (pas de normalisation de fuseau : une évaluation à 15 h ne doit pas basculer au lendemain) ;
            // seules les bornes de la période, lues en base, sont ramenées au jour de calendrier voulu.
            var jour = date.Value.Date;
            var d =DatesCalendaires.Normaliser(debut);
            var f = DatesCalendaires.Normaliser(fin);
            if (jour < d || jour > f)
            {
                resultat.AjouterErreur(ChampDate,
                    $"La date doit être comprise entre le {ReglesAnneeScolaire.Formater(d)} et le {ReglesAnneeScolaire.Formater(f)}.");
            }
        }

        return resultat;
    }
}
