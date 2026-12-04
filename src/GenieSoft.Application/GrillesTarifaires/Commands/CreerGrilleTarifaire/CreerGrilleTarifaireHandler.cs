using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.GrillesTarifaires.Commands.CreerGrilleTarifaire;

public sealed class CreerGrilleTarifaireHandler : IRequestHandler<CreerGrilleTarifaireCommand, Guid>
{
    private readonly IGrilleTarifaireRepository _grillesTarifaires;
    private readonly ITypeFraisRepository _typesFrais;
    private readonly IPeriodeFraisRepository _periodesFrais;
    private readonly INiveauClasseRepository _niveauxClasses;
    private readonly IUnitOfWork _uow;
    private readonly IAnneeScolaireRepository? _annees;

    public CreerGrilleTarifaireHandler(
        IGrilleTarifaireRepository grillesTarifaires, ITypeFraisRepository typesFrais,
        IPeriodeFraisRepository periodesFrais, INiveauClasseRepository niveauxClasses, IUnitOfWork uow, IAnneeScolaireRepository? annees = null)
    {
        _grillesTarifaires = grillesTarifaires;
        _typesFrais = typesFrais;
        _periodesFrais = periodesFrais;
        _niveauxClasses = niveauxClasses;
        _uow = uow;
        _annees = annees;
    }

    public async Task<Guid> Handle(CreerGrilleTarifaireCommand request, CancellationToken ct)
    {
        var typeFrais = await _typesFrais.ObtenirParIdAsync(request.TypeFraisId, ct);
        if (typeFrais is null || (!typeFrais.Systeme && typeFrais.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("type de frais");
        if (typeFrais.EstSupprime)
            throw new ErreurValidationException([$"« {typeFrais.Nom} » a été archivé et ne peut plus être utilisé."]);

        var periodeFrais = await _periodesFrais.ObtenirParIdAsync(request.PeriodeFraisId, ct);
        if (periodeFrais is null || (!periodeFrais.Systeme && periodeFrais.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("période de frais");
        if (periodeFrais.EstSupprime)
            throw new ErreurValidationException([$"« {periodeFrais.Libelle} » a été archivée et ne peut plus être utilisée."]);

        // Niveau de classe optionnel (RAPPORT.md §74) : null = tarif générique pour
        // tout le secteur × type d'enseignement, comme avant ce chantier.
        if (request.NiveauClasseId is { } niveauClasseId)
        {
            var niveauClasse = await _niveauxClasses.ObtenirParIdAsync(niveauClasseId, request.EtablissementId, ct);
            if (niveauClasse is null)
                throw new RessourceReferenceeIntrouvableException("niveau de classe");
        }

        var existante = await _grillesTarifaires.ObtenirParCombinaisonAsync(
            request.EtablissementId, request.TypeFraisId, request.PeriodeFraisId, request.Secteur, request.TypeEnseignement, request.NiveauClasseId, ct);
        if (existante is not null)
            throw new GrilleTarifaireDejaExistanteException();

        var grille = new GrilleTarifaire(
            request.EtablissementId, request.TypeFraisId, request.PeriodeFraisId, request.Secteur, request.TypeEnseignement,
            request.Montant, request.NiveauClasseId);

        // Travail 12c : rattachée à l'année qui couvre sa date.
        if (_annees is not null)
            grille.RattacherAnnee(AnneeScolaire.Active(await _annees.ObtenirToutesAsync(request.EtablissementId, ct), DateTime.UtcNow)?.Id);
        _grillesTarifaires.Ajouter(grille);
        await _uow.EnregistrerAsync(ct);

        return grille.Id;
    }
}
