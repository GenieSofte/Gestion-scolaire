using MediatR;

namespace GenieSoft.Application.Depenses.Commands.CreerDepense;

public sealed record CreerDepenseCommand(
    Guid EtablissementId, Guid CategorieDepenseId, Guid ModePaiementId, decimal Montant, DateTime DateDepense,
    string Fournisseur, string? ReferenceFacture, string? CheminJustificatif, string? Description, Guid? EnregistrePar,
    Guid? EnseignantId = null, DateTime? MoisPaye = null, decimal? NombreHeures = null) : IRequest<Guid>;
