using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Classes.Commands.ModifierClasse;

public sealed class ModifierClasseHandler : IRequestHandler<ModifierClasseCommand, Unit>
{
    private readonly IClasseRepository _classes;
    private readonly INiveauClasseRepository _niveauxClasses;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierClasseHandler(IClasseRepository classes, INiveauClasseRepository niveauxClasses, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _classes = classes;
        _niveauxClasses = niveauxClasses;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierClasseCommand request, CancellationToken ct)
    {
        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        // Contrôle seulement si le cycle change : une ancienne classe mal rangée se corrige en choisissant le cycle de son niveau.
        if (classe.Cycle != request.Cycle
            && await _niveauxClasses.ObtenirParIdAsync(classe.NiveauClasseId, request.EtablissementId, ct) is { } niveau
            && CoherenceLiens.Classe(request.Cycle, niveau.Cycle, niveau.Nom) is { } refus)
            throw new ErreurValidationException([refus]);

        // Contrôle seulement si le nom change : de deux anciennes classes en double, chacune reste modifiable le temps d'en renommer une.
        if (ReglesNomClasse.Cle(classe.Nom) != ReglesNomClasse.Cle(request.Nom)
            && ReglesNomClasse.Doublon(request.Nom, classe.AnneeScolaireId, classe.Id, await _classes.ObtenirToutesAsync(request.EtablissementId, ct)) is { } doublon)
            throw new ErreurValidationException([doublon]);

        classe.Modifier(request.Nom, request.Cycle, request.Capacite, request.Salle, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
