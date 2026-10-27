using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ICodeRattachementRepository
{
    /// <summary>Le code tel que normalisé (<see cref="Regles.ReglesCodeRattachement.Normaliser"/>), ou null s'il n'existe pas.</summary>
    Task<CodeRattachementEtablissement?> ObtenirParCodeAsync(string code, CancellationToken ct);

    void Ajouter(CodeRattachementEtablissement code);
}
