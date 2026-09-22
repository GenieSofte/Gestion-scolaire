using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Stages.Commands.CreerStage;

public sealed class CreerStageHandler : IRequestHandler<CreerStageCommand, Guid>
{
    private readonly IStageRepository _stages;
    private readonly IEleveRepository _eleves;
    private readonly IClasseRepository _classes;
    private readonly IEnseignantRepository _enseignants;
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IUnitOfWork _uow;

    public CreerStageHandler(
        IStageRepository stages,
        IEleveRepository eleves,
        IClasseRepository classes,
        IEnseignantRepository enseignants,
        IAnneeScolaireRepository anneesScolaires,
        IUnitOfWork uow)
    {
        _stages = stages;
        _eleves = eleves;
        _classes = classes;
        _enseignants = enseignants;
        _anneesScolaires = anneesScolaires;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerStageCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");
        if (classe.TypeEnseignement != TypeEnseignement.Professionnel)
            throw new DomainException("Un stage ne peut être créé que pour une classe de la filière professionnelle.");

        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantTuteurId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("tuteur pédagogique");

        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire");

        var stage = new Stage(
            request.EtablissementId, request.EleveId, request.ClasseId, request.AnneeScolaireId,
            request.NomEntreprise, request.AdresseEntreprise, request.ThemeStage, request.EnseignantTuteurId,
            request.NomMaitreStage, request.TelephoneMaitreStage, request.EmailMaitreStage,
            request.DateDebut, request.DateFin);

        _stages.Ajouter(stage);
        await _uow.EnregistrerAsync(ct);

        return stage.Id;
    }
}
