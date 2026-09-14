using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;

public sealed record AmorcerEtablissementCommand(
    string CodePays,
    string NomEtablissement,
    Secteur Secteur,
    string NomUtilisateurAdmin,
    string MotDePasseAdmin,
    string NomCompletAdmin) : IRequest<AmorcerEtablissementResult>;

public sealed record AmorcerEtablissementResult(Guid EtablissementId, Guid UtilisateurId);
