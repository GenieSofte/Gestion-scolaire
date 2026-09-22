namespace GenieSoft.Client.Utilitaires;

/// <summary>Répartit un nom sur 4 teintes d'avatar de façon déterministe.
/// N'utilise JAMAIS string.GetHashCode() : cette fonction est randomisée par
/// processus depuis .NET Core et ne serait pas stable d'un lancement de
/// l'application à l'autre — une simple somme ordinale des caractères
/// suffit et reste stable partout.</summary>
public static class TeinteAvatar
{
    public static int IndexPourNom(string nom)
    {
        var somme = 0;
        foreach (var c in nom) somme += c;
        return somme % 4;
    }
}
