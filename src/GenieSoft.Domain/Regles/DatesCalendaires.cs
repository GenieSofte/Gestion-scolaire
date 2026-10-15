namespace GenieSoft.Domain.Regles;

/// <summary>Une date de calendrier (début d'année, fin de trimestre) n'a pas d'heure ni de fuseau. Un sélecteur de date
/// renvoie pourtant un instant local (minuit, avec le décalage du poste) : convertir cet instant en UTC avant de l'enregistrer
/// peut reculer la date d'un jour pour un poste à l'est de Greenwich (01/09 à 00:00 en UTC+1 devient 31/08 à 23:00Z).
/// RAPPORT.md §96.2, point 18 : risque jusqu'ici non traité.</summary>
public static class DatesCalendaires
{
    /// <summary>Date de calendrier enregistrée : minuit UTC du JOUR choisi, quel que soit le décalage du sélecteur.</summary>
    public static DateTime DepuisSelecteur(DateTimeOffset choix) => DateTime.SpecifyKind(choix.Date, DateTimeKind.Utc);

    /// <summary>Valeur à ENREGISTRER pour un jour de calendrier : minuit UTC du jour, après normalisation (voir <see cref="Normaliser"/>).</summary>
    public static DateTime Enregistrable(DateTime valeur) => DateTime.SpecifyKind(Normaliser(valeur), DateTimeKind.Utc);

    /// <summary>Valeur à donner à un sélecteur de date pour afficher exactement ce jour de calendrier.</summary>
    public static DateTimeOffset VersSelecteur(DateTime jour) => new(Normaliser(jour), TimeSpan.Zero);

    /// <summary>Ramène une date lue en base au jour de calendrier voulu. Les valeurs enregistrées avant ce correctif peuvent
    /// valoir « la veille à 23:00 » : toute heure à partir de midi est arrondie au jour suivant, toute heure avant midi est
    /// tronquée — l'écart maximal d'un fuseau réel (de UTC-12 à UTC+12) est ainsi absorbé dans les deux sens.</summary>
    public static DateTime Normaliser(DateTime valeur) =>
        DateTime.SpecifyKind(valeur.TimeOfDay >= TimeSpan.FromHours(12) ? valeur.Date.AddDays(1) : valeur.Date, DateTimeKind.Unspecified);
}
