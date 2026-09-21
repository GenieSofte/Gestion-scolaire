using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.JournalAudit.Queries.ObtenirJournalAudit;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Journal d'audit de l'établissement — strictement en lecture seule, par aucun rôle (UC-016).</summary>
[ApiController]
[Route("api/journal-audit")]
public sealed class JournalAuditController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="JournalAuditController"/>.</summary>
    public JournalAuditController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les entrées du journal d'audit de l'établissement courant, les plus récentes en premier. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpGet]
    [RequierPermission("journal_audit.consulter")]
    public async Task<ActionResult<IReadOnlyList<JournalAuditEntreeDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirJournalAuditQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }
}
