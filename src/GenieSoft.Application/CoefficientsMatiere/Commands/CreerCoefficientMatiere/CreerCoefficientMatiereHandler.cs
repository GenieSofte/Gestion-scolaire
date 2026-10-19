using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CoefficientsMatiere.Commands.CreerCoefficientMatiere;

public sealed class CreerCoefficientMatiereHandler : IRequestHandler<CreerCoefficientMatiereCommand, Guid>
{
    private readonly ICoefficientMatiereRepository _coefficients;
    private readonly IMatiereRepository _matieres;
    private readonly INiveauClasseRepository _niveauxClasses;
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IUnitOfWork _uow;

    public CreerCoefficientMatiereHandler(
        ICoefficientMatiereRepository coefficients,
        IMatiereRepository matieres,
        INiveauClasseRepository niveauxClasses,
        IAnneeScolaireRepository anneesScolaires,
        IUnitOfWork uow)
    {
        _coefficients = coefficients;
        _matieres = matieres;
        _niveauxClasses = niveauxClasses;
        _anneesScolaires = anneesScolaires;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerCoefficientMatiereCommand request, CancellationToken ct)
    {
        var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId, request.EtablissementId, ct);
        if (matiere is null)
            throw new RessourceReferenceeIntrouvableException("matière");
        if (matiere.EstSupprime)
            throw new ErreurValidationException([$"« {matiere.Nom} » a été archivée et ne peut plus recevoir de coefficient."]);

        var niveauClasse = await _niveauxClasses.ObtenirParIdAsync(request.NiveauClasseId, request.EtablissementId, ct);
        if (niveauClasse is null)
            throw new RessourceReferenceeIntrouvableException("niveau de classe");

        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire");

        var coefficient = new CoefficientMatiere(request.EtablissementId, request.MatiereId, request.NiveauClasseId, request.AnneeScolaireId, request.Coefficient);

        _coefficients.Ajouter(coefficient);
        await _uow.EnregistrerAsync(ct);

        return coefficient.Id;
    }
}
