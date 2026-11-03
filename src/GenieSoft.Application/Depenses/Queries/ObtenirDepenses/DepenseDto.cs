namespace GenieSoft.Application.Depenses.Queries.ObtenirDepenses;

public sealed record DepenseDto(
    Guid Id, Guid CategorieDepenseId, Guid ModePaiementId, decimal Montant, DateTime DateDepense,
    string Fournisseur, string? ReferenceFacture, string? CheminJustificatif, string? Description,
    Guid? EnregistrePar, bool Annulee, string? MotifAnnulation,
    Guid? EnseignantId = null, DateTime? MoisPaye = null, decimal? NombreHeures = null);
