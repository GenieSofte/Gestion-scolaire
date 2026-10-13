using MediatR;

namespace GenieSoft.Application.Appareils.Commands.ChangerStatutLicenceAppareil;

public sealed record ChangerStatutLicenceAppareilCommand(Guid AppareilId, Guid EtablissementId, bool Autoriser, bool CiblerSecondaire = false) : IRequest<Unit>;
