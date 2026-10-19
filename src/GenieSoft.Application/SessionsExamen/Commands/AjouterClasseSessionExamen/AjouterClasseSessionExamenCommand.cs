using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.AjouterClasseSessionExamen;

public sealed record AjouterClasseSessionExamenCommand(
    Guid EtablissementId, Guid SessionExamenId, Guid ClasseId, Guid? UtilisateurId = null) : IRequest<int>;
