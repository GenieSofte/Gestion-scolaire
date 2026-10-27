using GenieSoft.Domain.Entities;
using MediatR;

namespace GenieSoft.Application.ReferentielPays.Commands.ModifierPays;

/// <summary>Remplace la fiche du pays <paramref name="Code"/> et la reporte sur ses établissements ; renvoie le nombre
/// d'établissements mis à jour.</summary>
public sealed record ModifierPaysCommand(string Code, FichePays Fiche) : IRequest<int>;
