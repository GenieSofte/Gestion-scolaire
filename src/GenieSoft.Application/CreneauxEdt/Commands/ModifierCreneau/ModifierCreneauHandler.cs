using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Commands.ModifierCreneau;

public sealed class ModifierCreneauHandler : IRequestHandler<ModifierCreneauCommand, Unit>
{
    private readonly ICreneauEdtRepository _creneaux;
    private readonly IMatiereRepository _matieres;
    private readonly IEnseignantRepository _enseignants;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierCreneauHandler(
        ICreneauEdtRepository creneaux, IMatiereRepository matieres, IEnseignantRepository enseignants, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _creneaux = creneaux;
        _matieres = matieres;
        _enseignants = enseignants;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierCreneauCommand request, CancellationToken ct)
    {
        var creneau = await _creneaux.ObtenirParIdAsync(request.CreneauId, request.EtablissementId, ct);
        if (creneau is null)
            throw new RessourceReferenceeIntrouvableException("créneau");

        var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId, request.EtablissementId, ct);
        if (matiere is null)
            throw new RessourceReferenceeIntrouvableException("matière");

        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        var creneauxExistants = await _creneaux.ObtenirTousAsync(request.EtablissementId, ct);
        CreneauEdtValidateur.VerifierAbsenceDeConflit(
            creneauxExistants, creneau.ClasseId, request.EnseignantId, request.JourSemaine, creneau.AnneeScolaireId,
            request.HeureDebut, request.HeureFin, creneauIdAExclure: creneau.Id);

        creneau.Modifier(request.MatiereId, request.EnseignantId, request.JourSemaine, request.HeureDebut, request.HeureFin, request.Salle, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
