namespace GenieSoft.Client.Data;

/// <summary>
/// Génère un identifiant d'appareil (GUID) une seule fois par poste et le
/// persiste dans un fichier texte simple à côté de la base locale — aucune
/// création de ligne Appareil côté serveur n'est nécessaire ici : ni
/// PousserChangementsHandler ni TirerChangementsHandler ne valident cet
/// identifiant contre une ligne existante (vérifié avant ce lot).
/// </summary>
public static class GestionnaireAppareil
{
    private const string NomFichier = "appareil-id.txt";

    public static Guid ObtenirOuGenererId(string dossier)
    {
        var chemin = Path.Combine(dossier, NomFichier);

        if (File.Exists(chemin) && Guid.TryParse(File.ReadAllText(chemin).Trim(), out var idExistant))
        {
            return idExistant;
        }

        var nouvelId = Guid.NewGuid();
        File.WriteAllText(chemin, nouvelId.ToString());
        return nouvelId;
    }
}
