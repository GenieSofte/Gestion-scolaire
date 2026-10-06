namespace GenieSoft.Domain.Interfaces;

/// <summary>Génère un mot de passe temporaire à forte entropie — utilisé à la
/// création d'un utilisateur et à la réinitialisation de mot de passe par un
/// administrateur, pour qu'aucun des deux ne dépende d'un mot de passe
/// inventé par l'opérateur humain (RAPPORT.md §62).</summary>
public interface IGenerateurMotDePasse
{
    string Generer();
}
