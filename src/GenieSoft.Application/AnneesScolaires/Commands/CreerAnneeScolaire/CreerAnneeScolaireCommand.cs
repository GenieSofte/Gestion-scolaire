using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.CreerAnneeScolaire;

public sealed record CreerAnneeScolaireCommand(Guid EtablissementId, string Libelle, DateTime DateDebut, DateTime DateFin)
    : IRequest<Guid>;
