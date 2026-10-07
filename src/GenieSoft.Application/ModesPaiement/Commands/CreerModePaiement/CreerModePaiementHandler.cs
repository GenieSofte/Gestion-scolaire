using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.ModesPaiement.Commands.CreerModePaiement;

/// <summary>Audit équipe pluridisciplinaire dédié à la modale "Enregistrer un paiement" (RAPPORT.md) :
/// vérifie désormais l'unicité du libellé (insensible à la casse/espaces, parmi les modes non
/// archivés visibles de l'établissement, système compris) — jusqu'ici absente à tous les niveaux
/// (Validator, Handler, entité Domain, index base), ce qui permettait d'accumuler des doublons.</summary>
public sealed class CreerModePaiementHandler : IRequestHandler<CreerModePaiementCommand, Guid>
{
    private readonly IModePaiementRepository _modesPaiement;
    private readonly IUnitOfWork _uow;

    public CreerModePaiementHandler(IModePaiementRepository modesPaiement, IUnitOfWork uow)
    {
        _modesPaiement = modesPaiement;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerModePaiementCommand request, CancellationToken ct)
    {
        var existants = await _modesPaiement.ObtenirTousAsync(request.EtablissementId, ct);
        var libelleNormalise = NormaliserLibelle(request.Libelle);
        if (existants.Any(m => !m.EstSupprime && NormaliserLibelle(m.Libelle) == libelleNormalise))
            throw new ErreurValidationException([$"Un mode de paiement nommé « {request.Libelle.Trim()} » existe déjà."]);

        var modePaiement = new ModePaiement(request.Code, request.Libelle, request.Systeme, request.EtablissementId);

        _modesPaiement.Ajouter(modePaiement);
        await _uow.EnregistrerAsync(ct);

        return modePaiement.Id;
    }

    private static string NormaliserLibelle(string libelle) => string.Join(' ', libelle.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
