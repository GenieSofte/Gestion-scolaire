using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Matieres.Commands.ModifierMatiere;

/// <param name="Presentation">Null : la place, le groupe et la nature de la matière sur le bulletin ne changent pas.</param>
public sealed record ModifierMatiereCommand(
    Guid EtablissementId, Guid MatiereId, string Nom, string? Code, PresentationMatiereBulletin? Presentation = null) : IRequest<Unit>;

public sealed record PresentationMatiereBulletin(int Ordre, string? Groupe, NatureMatiere Nature);
