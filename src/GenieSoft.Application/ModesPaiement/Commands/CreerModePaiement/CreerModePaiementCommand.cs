using MediatR;

namespace GenieSoft.Application.ModesPaiement.Commands.CreerModePaiement;

public sealed record CreerModePaiementCommand(string Code, string Libelle, bool Systeme, Guid? EtablissementId) : IRequest<Guid>;
