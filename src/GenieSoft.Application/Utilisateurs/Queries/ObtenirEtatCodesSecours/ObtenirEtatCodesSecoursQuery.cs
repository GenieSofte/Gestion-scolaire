using MediatR;

namespace GenieSoft.Application.Utilisateurs.Queries.ObtenirEtatCodesSecours;

public sealed record ObtenirEtatCodesSecoursQuery(Guid EtablissementId, Guid UtilisateurId) : IRequest<EtatCodesSecoursDto>;

/// <param name="Restants">Codes encore utilisables (0 : aucune série, ou tous utilisés).</param>
/// <param name="GenereLe">Date de la série en cours, ou null s'il n'y en a jamais eu.</param>
public sealed record EtatCodesSecoursDto(int Restants, DateTime? GenereLe);
