using GenieSoft.Domain.Entities;
using MediatR;

namespace GenieSoft.Application.ReferentielPays.Commands.CreerPays;

/// <summary>Ajoute un pays au référentiel depuis le dashboard de contrôle ; renvoie l'identifiant du pays créé.</summary>
public sealed record CreerPaysCommand(string Code, FichePays Fiche) : IRequest<Guid>;
