using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;

public sealed class ReinitialiserMotDePasseHandler : IRequestHandler<ReinitialiserMotDePasseCommand, Unit>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IPasswordHasher _hasher;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public ReinitialiserMotDePasseHandler(
        IUtilisateurRepository utilisateurs, IPasswordHasher hasher, IDateTimeProvider horloge,
        IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _hasher = hasher;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(ReinitialiserMotDePasseCommand request, CancellationToken ct)
    {
        // Portée établissement : une cible d'un autre établissement est indiscernable d'un identifiant inexistant.
        var cible = await _utilisateurs.ObtenirParIdAsync(request.UtilisateurCibleId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("Utilisateur");

        var maintenant = _horloge.Maintenant;
        cible.ReinitialiserMotDePasse(_hasher.Hacher(request.MotDePasseTemporaire), maintenant);

        if (request.AdministrateurId != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new { reinitialisation = true });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, request.AdministrateurId, ActionsAudit.ReinitialisationMotDePasse, maintenant,
                ModulesAudit.Utilisateur, nameof(Utilisateur), cible.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
