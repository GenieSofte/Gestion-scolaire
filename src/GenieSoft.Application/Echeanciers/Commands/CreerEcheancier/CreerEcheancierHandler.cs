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

    public CreerEcheancierHandler(
        IEcheancierRepository echeanciers, IEleveRepository eleves, ITypeFraisRepository typesFrais,
        IPeriodeFraisRepository periodesFrais, IUnitOfWork uow)
    {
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

        // Un élève ne peut avoir qu'un seul échéancier actif pour un même type de frais × période —
        // sinon chaque nouvelle assignation s'ajoute aux précédentes et dépasse silencieusement le
        // tarif défini par la grille pour cette période (bug réel signalé le 2026-10-12). Pour
        // corriger un échéancier existant, passer par ModifierEcheancierCommand (refusé lui aussi
        // dès qu'un paiement a été enregistré).
        var echeanciersExistants = await _echeanciers.ObtenirTousAsync(request.EtablissementId, ct);
        if (echeanciersExistants.Any(e => e.EleveId == request.EleveId && e.TypeFraisId == request.TypeFraisId && e.PeriodeFraisId == request.PeriodeFraisId))
            throw new ErreurValidationException(["Un échéancier existe déjà pour cet élève, ce type de frais et cette période. Modifiez-le plutôt que d'en créer un second."]);

        var echeancier = new Echeancier(
            request.EtablissementId, request.EleveId, request.TypeFraisId, request.PeriodeFraisId, request.MontantTotal, request.Echeance,
            request.MontantReduction, request.MotifReduction);

        _echeanciers.Ajouter(echeancier);
        await _uow.EnregistrerAsync(ct);

        return echeancier.Id;
    }
}
