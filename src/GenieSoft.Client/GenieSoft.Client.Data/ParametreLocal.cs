namespace GenieSoft.Client.Data;

/// <summary>
/// Paire clé/valeur locale à ce poste (curseurs, marqueurs techniques...).
/// Jamais synchronisée.
/// </summary>
public sealed class ParametreLocal
{
    public string Cle { get; private set; } = null!;
    public string Valeur { get; private set; } = null!;

    private ParametreLocal()
    {
    }

    public ParametreLocal(string cle, string valeur)
    {
        Cle = cle;
        Valeur = valeur;
    }

    public void ChangerValeur(string valeur) => Valeur = valeur;
}
