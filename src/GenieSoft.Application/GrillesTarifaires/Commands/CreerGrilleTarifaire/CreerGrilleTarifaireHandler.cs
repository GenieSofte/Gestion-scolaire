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
    private readonly IUnitOfWork _uow;

    public CreerGrilleTarifaireHandler(
        IGrilleTarifaireRepository grillesTarifaires, ITypeFraisRepository typesFrais,
        IPeriodeFraisRepository periodesFrais, IUnitOfWork uow)
    {
        _grillesTarifaires = grillesTarifaires;
        _typesFrais = typesFrais;
        _periodesFrais = periodesFrais;
        _uow = uow;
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

        var existante = await _grillesTarifaires.ObtenirParCombinaisonAsync(
            request.EtablissementId, request.TypeFraisId, request.PeriodeFraisId, request.Secteur, request.TypeEnseignement, ct);
        if (existante is not null)
            throw new GrilleTarifaireDejaExistanteException();

        var grille = new GrilleTarifaire(request.EtablissementId, request.TypeFraisId, request.PeriodeFraisId, request.Secteur, request.TypeEnseignement, request.Montant);

        _grillesTarifaires.Ajouter(grille);
        await _uow.EnregistrerAsync(ct);

        return grille.Id;
    }
}
