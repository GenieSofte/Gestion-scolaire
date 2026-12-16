namespace GenieSoft.Domain.Interfaces;

/// <summary>Registre des cartes scolaires, côté serveur (RAPPORT.md §127.6-D) : sert à revalider au push qu'un élève n'a qu'une carte valable
/// par année, même quand deux postes hors ligne en ont émis une chacun.</summary>
public interface ICartesScolairesRepository
{
    /// <summary>Vrai si l'élève a, pour l'année, une carte valable autre que <paramref name="carteId"/>.</summary>
    Task<bool> ExisteAutreCarteValableAsync(Guid etablissementId, Guid eleveId, Guid anneeScolaireId, Guid carteId, CancellationToken ct);

    /// <summary>Vrai si une autre carte de l'établissement porte déjà ce numéro (§221 : un matricule corrigé peut être réattribué).</summary>
    Task<bool> ExisteNumeroAsync(Guid etablissementId, string numero, Guid carteId, CancellationToken ct);

    /// <summary>Vrai si une autre carte de l'établissement porte déjà ce code court (§231 : deux postes hors ligne, une chance sur des milliards).</summary>
    Task<bool> ExisteCodeAsync(Guid etablissementId, string code, Guid carteId, CancellationToken ct);

    /// <summary>Ce que lit la page publique de vérification (RAPPORT.md §232), sans école courante : l'école au code <paramref name="codeEcole"/>
    /// (null si aucune), et sa carte au code <paramref name="code"/> (null si aucune).</summary>
    Task<VerificationCarteLue?> LirePourVerificationAsync(string codeEcole, string code, CancellationToken ct);
}

/// <summary>L'école et la carte lues pour la page publique de vérification (RAPPORT.md §232).</summary>
public sealed record VerificationCarteLue(EcoleCarteLue Ecole, CarteScolaireLue? Carte);

/// <summary>L'en-tête de la page : nom, ville, téléphone et logo (data URI) de l'école.</summary>
public sealed record EcoleCarteLue(string Nom, string? Ville, string? Telephone, string? Logo);

/// <summary>Une carte et son élève : <paramref name="Classe"/> est null si l'élève n'est plus inscrit pour l'année de la carte, <paramref name="Photo"/>
/// le JPEG de sa photo (null sans photo).</summary>
public sealed record CarteScolaireLue(
    Enums.StatutCarteScolaire Statut, string Nom, string Prenom, bool EleveActif, string? Classe, string Annee, DateTime FinAnnee, byte[]? Photo);
