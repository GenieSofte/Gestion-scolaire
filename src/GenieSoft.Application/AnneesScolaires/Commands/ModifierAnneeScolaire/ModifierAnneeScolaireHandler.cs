using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.ModifierAnneeScolaire;

public sealed class ModifierAnneeScolaireHandler : IRequestHandler<ModifierAnneeScolaireCommand, Unit>
{
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;
    private readonly IPeriodeNotationRepository? _periodes;

    public ModifierAnneeScolaireHandler(IAnneeScolaireRepository anneesScolaires, IDateTimeProvider horloge, IUnitOfWork uow,
        IPeriodeNotationRepository? periodes = null)
    {
        _periodes = periodes;
        _anneesScolaires = anneesScolaires;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierAnneeScolaireCommand request, CancellationToken ct)
    {
        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("annee_scolaire");

        IReadOnlyList<GenieSoft.Domain.Entities.PeriodeNotation> periodes = _periodes is null ? [] : await _periodes.ObtenirToutesAsync(request.EtablissementId, ct);
        var toutes = await _anneesScolaires.ObtenirToutesAsync(request.EtablissementId, ct);
        ReglesAnneeScolaire.Valider(request.Libelle, request.DateDebut, request.DateFin,
            ReglesAnneeScolaire.Existantes(toutes), ignorerId: anneeScolaire.Id,
            periodesDeLAnnee: periodes.Where(p => p.AnneeScolaireId == anneeScolaire.Id && !p.EstSupprime)
                .Select(p => new PeriodeExistante(p.Id, p.Nom, p.DateDebut, p.DateFin)))
            .LeverSiInvalide();

        anneeScolaire.Modifier(TexteNormalise.Nettoyer(request.Libelle), request.DateDebut, request.DateFin, _horloge.Maintenant,
            ReglesStatutAnnee.Calculer(anneeScolaire, toutes, _horloge.Maintenant));
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
