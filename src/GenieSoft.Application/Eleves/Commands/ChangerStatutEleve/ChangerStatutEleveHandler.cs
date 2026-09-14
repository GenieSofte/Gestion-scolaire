using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Eleves.Commands.ChangerStatutEleve;

public sealed class ChangerStatutEleveHandler : IRequestHandler<ChangerStatutEleveCommand, Unit>
{
    private readonly IEleveRepository _eleves;
    private readonly IStatutEleveRepository _statuts;
    private readonly IHistoriqueStatutEleveRepository _journal;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ChangerStatutEleveHandler(
        IEleveRepository eleves, IStatutEleveRepository statuts, IHistoriqueStatutEleveRepository journal, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _eleves = eleves;
        _statuts = statuts;
        _journal = journal;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutEleveCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var nouveauStatut = await _statuts.ObtenirParIdAsync(request.NouveauStatutId, ct);
        if (nouveauStatut is null || (!nouveauStatut.Systeme && nouveauStatut.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("nouveau statut élève");

        // CAPTURE-BEFORE-MUTATE : on lit l'ancien statut et on capture son Code
        // AVANT tout appel à eleve.ChangerStatut, qui écraserait StatutEleveId.
        var ancienStatut = await _statuts.ObtenirParIdAsync(eleve.StatutEleveId, ct);
        if (ancienStatut is null)
            throw new RessourceReferenceeIntrouvableException("statut élève actuel");

        var ancienStatutCode = ancienStatut.Code;

        var maintenant = _horloge.Maintenant;

        eleve.ChangerStatut(request.NouveauStatutId, maintenant);

        var entree = new HistoriqueStatutEleve(request.EtablissementId, request.EleveId, ancienStatutCode, nouveauStatut.Code, maintenant, request.ChangePar);

        _journal.Ajouter(entree);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
