namespace GenieSoft.Domain.Regles;

/// <summary>Bornes de l'année à laquelle une période est rattachée.</summary>
public sealed record BornesAnnee(string Libelle, DateTime DateDebut, DateTime DateFin);

/// <summary>Règles de création et de modification d'une période de notation (trimestre, semestre…) — RAPPORT.md §96, Phase 1 :
/// nom non vide et unique dans l'année, dates cohérentes, période DANS les dates de l'année (auparavant seul le chevauchement
/// entre périodes était contrôlé, et seulement côté interface), aucun chevauchement, trou anormal signalé.</summary>
public static class ReglesPeriodeNotation
{
    public const string ChampNom = "Nom";
    public const string ChampDateDebut = "DateDebut";
    public const string ChampDateFin = "DateFin";

    public const int LongueurNomMax = 50;

    /// <summary>Au-delà de ce nombre de jours sans période entre deux périodes voisines, un avertissement est affiché (des vacances
    /// de quelques semaines entre deux trimestres sont normales).</summary>
    private const int TrouAnormalJours = 45;

    public static ResultatValidation Valider(
        string? nom, DateTime? dateDebut, DateTime? dateFin, BornesAnnee? annee,
        IEnumerable<PeriodeExistante> autresPeriodesDeLAnnee, Guid? ignorerId = null)
    {
        var resultat = new ResultatValidation();
        var autres = autresPeriodesDeLAnnee.Where(p => p.Id != ignorerId).ToList();

        var propre = TexteNormalise.Nettoyer(nom);
        if (propre.Length == 0)
        {
            resultat.AjouterErreur(ChampNom, "Le nom est obligatoire (ex. « Trimestre 1 »).");
        }
        else if (propre.Length > LongueurNomMax)
        {
            resultat.AjouterErreur(ChampNom, $"Le nom ne peut pas dépasser {LongueurNomMax} caractères.");
        }
        else if (TexteNormalise.ContientCaracteresInterdits(propre))
        {
            resultat.AjouterErreur(ChampNom, "Le nom contient des caractères non autorisés. Utilisez des lettres, des chiffres et des tirets.");
        }
        else
        {
            var cle = TexteNormalise.Cle(propre);
            var doublon = autres.FirstOrDefault(p => TexteNormalise.Cle(p.Nom) == cle);
            if (doublon is not null)
            {
                resultat.AjouterErreur(ChampNom, $"Une période nommée {TexteNormalise.Nettoyer(doublon.Nom)} existe déjà dans cette année scolaire.");
            }
        }

        DateTime? debut = dateDebut is { } d0 ? DatesCalendaires.Normaliser(d0) : null;
        DateTime? fin = dateFin is { } f0 ? DatesCalendaires.Normaliser(f0) : null;

        if (debut is null)
        {
            resultat.AjouterErreur(ChampDateDebut, "La date de début est obligatoire.");
        }

        if (fin is null)
        {
            resultat.AjouterErreur(ChampDateFin, "La date de fin est obligatoire.");
        }
        else if (debut is not null && fin <= debut)
        {
            resultat.AjouterErreur(ChampDateFin, "La date de fin doit être postérieure à la date de début.");
        }

        if (debut is not { } dd || fin is not { } ff || resultat.Erreur(ChampDateFin) is not null)
        {
            return resultat;
        }

        if (annee is not null)
        {
            var ad = DatesCalendaires.Normaliser(annee.DateDebut);
            var af = DatesCalendaires.Normaliser(annee.DateFin);
            if (dd < ad || ff > af)
            {
                resultat.AjouterErreur(dd < ad ? ChampDateDebut : ChampDateFin,
                    $"Cette période dépasse les dates de l'année {TexteNormalise.Nettoyer(annee.Libelle)} " +
                    $"({ReglesAnneeScolaire.Formater(ad)} – {ReglesAnneeScolaire.Formater(af)}).");
            }
        }

        var voisines = autres
            .Select(p => (Periode: p, Debut: DatesCalendaires.Normaliser(p.DateDebut), Fin: DatesCalendaires.Normaliser(p.DateFin)))
            .OrderBy(p => p.Debut)
            .ToList();

        var chevauchee = voisines.FirstOrDefault(p => dd <= p.Fin && p.Debut <= ff);
        if (chevauchee.Periode is not null && resultat.Erreur(ChampDateFin) is null)
        {
            resultat.AjouterErreur(ChampDateFin,
                $"Cette période chevauche « {TexteNormalise.Nettoyer(chevauchee.Periode.Nom)} » " +
                $"({ReglesAnneeScolaire.Formater(chevauchee.Debut)} – {ReglesAnneeScolaire.Formater(chevauchee.Fin)}).");
        }
        else if (chevauchee.Periode is null)
        {
            var precedente = voisines.Where(p => p.Fin < dd).OrderByDescending(p => p.Fin).FirstOrDefault();
            var suivante = voisines.Where(p => p.Debut > ff).OrderBy(p => p.Debut).FirstOrDefault();
            if (precedente.Periode is not null && (dd - precedente.Fin).TotalDays > TrouAnormalJours)
            {
                resultat.AjouterAvertissement(ChampDateDebut,
                    $"Il y a {(dd - precedente.Fin).TotalDays:0} jours entre « {TexteNormalise.Nettoyer(precedente.Periode.Nom)} » et cette période. Est-ce voulu ?");
            }
            else if (suivante.Periode is not null && (suivante.Debut - ff).TotalDays > TrouAnormalJours)
            {
                resultat.AjouterAvertissement(ChampDateFin,
                    $"Il y a {(suivante.Debut - ff).TotalDays:0} jours entre cette période et « {TexteNormalise.Nettoyer(suivante.Periode.Nom)} ». Est-ce voulu ?");
            }
        }

        return resultat;
    }
}
