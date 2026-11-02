using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.CreerEnseignant;

public sealed class CreerEnseignantHandler : IRequestHandler<CreerEnseignantCommand, Guid>
{
    private readonly IEnseignantRepository _enseignants;
    private readonly IStatutEnseignantRepository _statutsEnseignants;
    private readonly IMatiereRepository _matieres;
    private readonly IEnseignantMatiereRepository _enseignantsMatieres;
    private readonly IUnitOfWork _uow;

    public CreerEnseignantHandler(
        IEnseignantRepository enseignants, IStatutEnseignantRepository statutsEnseignants,
        IMatiereRepository matieres, IEnseignantMatiereRepository enseignantsMatieres, IUnitOfWork uow)
    {
        _enseignants = enseignants;
        _statutsEnseignants = statutsEnseignants;
        _matieres = matieres;
        _enseignantsMatieres = enseignantsMatieres;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerEnseignantCommand request, CancellationToken ct)
    {
        var statutEnseignant = await _statutsEnseignants.ObtenirParIdAsync(request.StatutEnseignantId, ct);
        if (statutEnseignant is null || (!statutEnseignant.Systeme && statutEnseignant.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("statut enseignant");

        var matiereIds = (request.MatiereIds ?? []).Distinct().ToList();
        if (matiereIds.Count > 0)
        {
            var matieresEtablissement = await _matieres.ObtenirToutesAsync(request.EtablissementId, ct);
            var idsConnus = matieresEtablissement.Where(m => !m.EstSupprime).Select(m => m.Id).ToHashSet();
            if (matiereIds.Any(id => !idsConnus.Contains(id)))
                throw new RessourceReferenceeIntrouvableException("matière");
        }

        var enseignant = new Enseignant(
            request.EtablissementId,
            request.Prenom,
            request.Nom,
            request.StatutEnseignantId,
            request.CodeEnseignant,
            request.Sexe,
            request.Telephone,
            request.Qualification,
            request.Specialite,
            request.Email,
            request.NumeroCarteIdentite,
            request.AnneesExperience);

        _enseignants.Ajouter(enseignant);

        foreach (var matiereId in matiereIds)
            _enseignantsMatieres.Ajouter(new EnseignantMatiere(request.EtablissementId, enseignant.Id, matiereId));

        await _uow.EnregistrerAsync(ct);

        return enseignant.Id;
    }
}
