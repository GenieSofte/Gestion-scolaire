using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Classes.Queries.ObtenirClasses;

public sealed class ObtenirClassesHandler : IRequestHandler<ObtenirClassesQuery, IReadOnlyList<ClasseDto>>
{
    private readonly IClasseRepository _classes;

    public ObtenirClassesHandler(IClasseRepository classes) => _classes = classes;

    public async Task<IReadOnlyList<ClasseDto>> Handle(ObtenirClassesQuery request, CancellationToken ct)
    {
        var classes = await _classes.ObtenirToutesAsync(request.EtablissementId, ct);
        return classes
            .Select(c => new ClasseDto(c.Id, c.Nom, c.NiveauClasseId, c.FiliereId, c.AnneeScolaireId, c.Capacite, c.Cycle, c.TypeEnseignement, c.Salle, c.EstSupprime))
            .ToList();
    }
}
