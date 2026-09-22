using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.ModifierAnneeScolaire;

public sealed record ModifierAnneeScolaireCommand(Guid EtablissementId, Guid AnneeScolaireId, string Libelle, DateTime DateDebut, DateTime DateFin) : IRequest<Unit>;
