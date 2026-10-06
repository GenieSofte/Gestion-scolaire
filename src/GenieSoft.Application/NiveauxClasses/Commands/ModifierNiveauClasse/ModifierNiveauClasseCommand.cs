using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.NiveauxClasses.Commands.ModifierNiveauClasse;

public sealed record ModifierNiveauClasseCommand(Guid EtablissementId, Guid NiveauClasseId, string Nom, TypeExamen? TypeExamenAssocie) : IRequest<Unit>;
