namespace GenieSoft.Domain.Interfaces;

/// <summary>Travail 13c : stockage des fichiers hors de la base. Un même fichier (même empreinte) n'est écrit qu'une fois par école.
/// Inactif (<see cref="EstActif"/> faux) tant qu'aucun dossier n'est configuré : le contenu reste alors en base, comme avant.</summary>
public interface IStockageDocuments
{
    bool EstActif { get; }

    /// <summary>Écrit le fichier (sauf s'il existe déjà) et renvoie sa clé.</summary>
    Task<string> EcrireAsync(Guid etablissementId, string empreinte, byte[] contenu, CancellationToken ct);

    Task<byte[]> LireAsync(string cle, CancellationToken ct);
}
