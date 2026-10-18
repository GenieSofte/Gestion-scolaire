namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Mention d'un bulletin d'après la moyenne générale. Extraite de BulletinViewModel (RAPPORT.md §106) pour que le bulletin ET la Fiche Élève disent la même chose
/// de la même moyenne : deux copies auraient fini par diverger. Mêmes seuils que BulletinCalculateur.CalculerAppreciation côté serveur (Application, non référencé par le Client) :
/// aucune règle officielle n'existe, seuils standard francophones posés comme défaut d'équipe.</summary>
public static class MentionsBulletin
{
    public static string Calculer(decimal moyenne) => moyenne switch
    {
        >= 16m => "Félicitations",
        >= 14m => "Encouragements",
        >= 12m => "Satisfaisant",
        >= 10m => "Passable",
        _ => "Insuffisant",
    };
}
