using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Echeanciers.Commands.CreerEcheancier;

public sealed class CreerEcheancierHandler : IRequestHandler<CreerEcheancierCommand, Guid>
{
    private readonly IEcheancierRepository _echeanciers;
    private readonly IEleveRepository _eleves;
    private readonly ITypeFraisRepository _typesFrais;
    private readonly IPeriodeFraisRepository _periodesFrais;
    private readonly IUnitOfWork _uow;
    private readonly IAnneeScolaireRepository _annees;
    private readonly IDateTimeProvider _horloge;

    public CreerEcheancierHandler(
        IEcheancierRepository echeanciers, IEleveRepository eleves, ITypeFraisRepository typesFrais,
        IPeriodeFraisRepository periodesFrais, IUnitOfWork uow, IAnneeScolaireRepository annees, IDateTimeProvider horloge)
    {
        _annees = annees;
        _horloge = horloge;
        _echeanciers = echeanciers;
        _eleves = eleves;
        _typesFrais = typesFrais;
        _periodesFrais = periodesFrais;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerEcheancierCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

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

        var anneeId = await AnneeEcheancier.ResoudreAsync(_annees, request.EtablissementId, request.AnneeScolaireId, _horloge.Maintenant, ct);

        // Un élève ne peut avoir qu'un seul échéancier actif pour un même type de frais × période × année (§153) —
        // sinon chaque nouvelle assignation s'ajoute aux précédentes et dépasse silencieusement le
        // tarif défini par la grille pour cette période (bug réel signalé le 2026-10-12). Pour
        // corriger un échéancier existant, passer par ModifierEcheancierCommand (refusé lui aussi
        // dès qu'un paiement a été enregistré).
        var echeanciersExistants = await _echeanciers.ObtenirTousAsync(request.EtablissementId, ct);
        if (Echeancier.MotifDoublon(echeanciersExistants, request.EleveId, request.TypeFraisId, request.PeriodeFraisId, anneeId, !typeFrais.Recurrent) is { } doublon)
            throw new ErreurValidationException([doublon]);

        var echeancier = new Echeancier(
            request.EtablissementId, request.EleveId, request.TypeFraisId, request.PeriodeFraisId, anneeId, request.MontantTotal, request.Echeance,
            request.MontantReduction, request.MotifReduction,
            Echeancier.IdentifiantLibre(echeanciersExistants, request.EtablissementId, request.EleveId, request.TypeFraisId, request.PeriodeFraisId, anneeId, !typeFrais.Recurrent));

        _echeanciers.Ajouter(echeancier);
        await _uow.EnregistrerAsync(ct);

        return echeancier.Id;
    }
}
