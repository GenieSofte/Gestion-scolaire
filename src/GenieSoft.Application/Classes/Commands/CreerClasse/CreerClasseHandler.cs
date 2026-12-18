using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Classes.Commands.CreerClasse;

public sealed class CreerClasseHandler : IRequestHandler<CreerClasseCommand, Guid>
{
    private readonly IClasseRepository _classes;
    private readonly INiveauClasseRepository _niveauxClasses;
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IFiliereRepository _filieres;
    private readonly IUnitOfWork _uow;

    public CreerClasseHandler(
        IClasseRepository classes,
        INiveauClasseRepository niveauxClasses,
        IAnneeScolaireRepository anneesScolaires,
        IFiliereRepository filieres,
        IUnitOfWork uow)
    {
        _classes = classes;
        _niveauxClasses = niveauxClasses;
        _anneesScolaires = anneesScolaires;
        _filieres = filieres;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerClasseCommand request, CancellationToken ct)
    {
        var niveauClasse = await _niveauxClasses.ObtenirParIdAsync(request.NiveauClasseId, request.EtablissementId, ct);
        if (niveauClasse is null)
            throw new RessourceReferenceeIntrouvableException("niveau de classe");

        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire");

        if (request.FiliereId.HasValue)
        {
            var filiere = await _filieres.ObtenirParIdAsync(request.FiliereId.Value, request.EtablissementId, ct);
            if (filiere is null)
                throw new RessourceReferenceeIntrouvableException("filière");
        }

        if (CoherenceLiens.Classe(request.Cycle, niveauClasse.Cycle, niveauClasse.Nom) is { } refus)
            throw new ErreurValidationException([refus]);

        if (ReglesNomClasse.Doublon(request.Nom, request.AnneeScolaireId, Guid.Empty, await _classes.ObtenirToutesAsync(request.EtablissementId, ct)) is { } doublon)
            throw new ErreurValidationException([doublon]);

        var classe = new Classe(
            request.EtablissementId,
            request.Nom,
            request.NiveauClasseId,
            request.AnneeScolaireId,
            request.Cycle,
            request.TypeEnseignement,
            request.FiliereId,
            request.Capacite,
            request.Salle);

        _classes.Ajouter(classe);
        await _uow.EnregistrerAsync(ct);

        return classe.Id;
    }
}
