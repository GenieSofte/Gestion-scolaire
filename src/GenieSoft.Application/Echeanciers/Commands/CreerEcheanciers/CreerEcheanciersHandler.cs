using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Echeanciers.Commands.CreerEcheanciers;

/// <summary>Point 13.1 de l'audit — assignation multi-périodes, transactionnelle
/// (tout ou rien) : toutes les périodes sont validées AVANT qu'aucun
/// <see cref="Echeancier"/> ne soit créé, pour qu'un seul échec (période déjà
/// assignée, archivée, etc.) annule l'opération entière plutôt que de laisser
/// certaines périodes assignées et d'autres non. Réplique exactement les
/// gardes de <see cref="GenieSoft.Application.Echeanciers.Commands.CreerEcheancier.CreerEcheancierHandler"/>,
/// une fois par période.</summary>
public sealed class CreerEcheanciersHandler : IRequestHandler<CreerEcheanciersCommand, IReadOnlyList<Guid>>
{
    private readonly IEcheancierRepository _echeanciers;
    private readonly IEleveRepository _eleves;
    private readonly ITypeFraisRepository _typesFrais;
    private readonly IPeriodeFraisRepository _periodesFrais;
    private readonly IUnitOfWork _uow;
    private readonly IAnneeScolaireRepository _annees;
    private readonly IDateTimeProvider _horloge;

    public CreerEcheanciersHandler(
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

    public async Task<IReadOnlyList<Guid>> Handle(CreerEcheanciersCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var typeFrais = await _typesFrais.ObtenirParIdAsync(request.TypeFraisId, ct);
        if (typeFrais is null || (!typeFrais.Systeme && typeFrais.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("type de frais");
        if (typeFrais.EstSupprime)
            throw new ErreurValidationException([$"« {typeFrais.Nom} » a été archivé et ne peut plus être utilisé."]);

        var anneeId = await AnneeEcheancier.ResoudreAsync(_annees, request.EtablissementId, request.AnneeScolaireId, _horloge.Maintenant, ct);
        var echeanciersExistants = await _echeanciers.ObtenirTousAsync(request.EtablissementId, ct);
        // Type payé une seule fois par an (§152) : une seule période, et aucun autre échéancier de ce type la même année (§153).
        if (!typeFrais.Recurrent && request.Periodes.Count > 1)
            throw new ErreurValidationException([$"« {typeFrais.Nom} » se paie une seule fois par an : choisissez une seule période."]);
        var periodesDejaVues = new HashSet<Guid>();
        var erreurs = new List<string>();
        var periodesValidees = new List<(Domain.Entities.PeriodeFrais Periode, DateTime? Echeance)>();

        foreach (var item in request.Periodes)
        {
            if (!periodesDejaVues.Add(item.PeriodeFraisId))
            {
                erreurs.Add("Une même période ne peut pas être sélectionnée deux fois.");
                continue;
            }

            var periodeFrais = await _periodesFrais.ObtenirParIdAsync(item.PeriodeFraisId, ct);
            if (periodeFrais is null || (!periodeFrais.Systeme && periodeFrais.EtablissementId != request.EtablissementId))
            {
                erreurs.Add("Une des périodes sélectionnées est introuvable.");
                continue;
            }
            if (periodeFrais.EstSupprime)
            {
                erreurs.Add($"« {periodeFrais.Libelle} » a été archivée et ne peut plus être utilisée.");
                continue;
            }

            // Même garde que CreerEcheancierHandler (bug réel signalé le 2026-10-12) :
            // un élève ne peut avoir qu'un seul échéancier actif par (type, période, année).
            if (Echeancier.MotifDoublon(echeanciersExistants, request.EleveId, request.TypeFraisId, item.PeriodeFraisId, anneeId, !typeFrais.Recurrent) is not null)
            {
                erreurs.Add($"Un échéancier existe déjà pour « {periodeFrais.Libelle} » cette année scolaire. Modifiez-le plutôt que d'en créer un second.");
                continue;
            }

            periodesValidees.Add((periodeFrais, item.Echeance));
        }

        if (erreurs.Count > 0)
            throw new ErreurValidationException(erreurs);

        var idsCrees = new List<Guid>();
        foreach (var (periode, echeance) in periodesValidees)
        {
            var echeancier = new Echeancier(
                request.EtablissementId, request.EleveId, request.TypeFraisId, periode.Id, anneeId, request.MontantTotal, echeance,
                request.MontantReduction, request.MotifReduction,
                Echeancier.IdentifiantLibre(echeanciersExistants, request.EtablissementId, request.EleveId, request.TypeFraisId, periode.Id, anneeId, !typeFrais.Recurrent));
            _echeanciers.Ajouter(echeancier);
            idsCrees.Add(echeancier.Id);
        }

        await _uow.EnregistrerAsync(ct);

        return idsCrees;
    }
}
