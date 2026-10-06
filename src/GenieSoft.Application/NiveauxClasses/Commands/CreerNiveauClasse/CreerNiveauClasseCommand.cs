using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.NiveauxClasses.Commands.CreerNiveauClasse;

public sealed record CreerNiveauClasseCommand(Guid EtablissementId, string Nom, Cycle Cycle, TypeExamen? TypeExamenAssocie = null) : IRequest<Guid>;
