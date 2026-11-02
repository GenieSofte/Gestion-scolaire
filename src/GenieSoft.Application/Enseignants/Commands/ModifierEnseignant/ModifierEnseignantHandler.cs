using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.ModifierEnseignant;

public sealed class ModifierEnseignantHandler : IRequestHandler<ModifierEnseignantCommand, Unit>
{
    private readonly IEnseignantRepository _enseignants;
    private readonly IStatutEnseignantRepository _statutsEnseignants;
    private readonly IMatiereRepository _matieres;
    private readonly IEnseignantMatiereRepository _enseignantsMatieres;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierEnseignantHandler(
        IEnseignantRepository enseignants, IStatutEnseignantRepository statutsEnseignants,
        IMatiereRepository matieres, IEnseignantMatiereRepository enseignantsMatieres,
        IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _enseignants = enseignants;
        _statutsEnseignants = statutsEnseignants;
        _matieres = matieres;
        _enseignantsMatieres = enseignantsMatieres;
        _horloge = horloge;
        _uow = uow;
    }

    /// <summary>MatiereIds à <c>null</c> laisse les matières enseignées
    /// inchangées (cas de la modale "Modifier", qui ne les édite pas encore) ;
    /// une liste non nulle (même vide) REMPLACE intégralement l'ensemble
    /// existant — sémantique attendue d'un sélecteur à cases à cocher.</summary>
    public async Task<Unit> Handle(ModifierEnseignantCommand request, CancellationToken ct)
    {
        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        var statutEnseignant = await _statutsEnseignants.ObtenirParIdAsync(request.StatutEnseignantId, ct);
        if (statutEnseignant is null || (!statutEnseignant.Systeme && statutEnseignant.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("statut enseignant");

        enseignant.Modifier(
            request.Prenom, request.Nom, request.StatutEnseignantId, request.Sexe, request.Telephone,
            request.Qualification, request.Specialite, request.Email,
            request.NumeroCarteIdentite, request.AnneesExperience, _horloge.Maintenant);

        if (request.MatiereIds is { } matiereIds)
        {
            var nouveauxIds = matiereIds.Distinct().ToList();
            if (nouveauxIds.Count > 0)
            {
                var matieresEtablissement = await _matieres.ObtenirToutesAsync(request.EtablissementId, ct);
                var idsConnus = matieresEtablissement.Where(m => !m.EstSupprime).Select(m => m.Id).ToHashSet();
                if (nouveauxIds.Any(id => !idsConnus.Contains(id)))
                    throw new RessourceReferenceeIntrouvableException("matière");
            }

            var existantes = await _enseignantsMatieres.ObtenirParEnseignantAsync(request.EnseignantId, request.EtablissementId, ct);
            foreach (var existante in existantes.Where(e => !nouveauxIds.Contains(e.MatiereId)))
                _enseignantsMatieres.Supprimer(existante);

            var idsExistants = existantes.Select(e => e.MatiereId).ToHashSet();
            foreach (var id in nouveauxIds.Where(id => !idsExistants.Contains(id)))
                _enseignantsMatieres.Ajouter(new EnseignantMatiere(request.EtablissementId, request.EnseignantId, id));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
