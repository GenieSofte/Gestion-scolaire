using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Echeanciers.Commands.CreerEcheancier;
using GenieSoft.Application.Echeanciers.Commands.CreerEcheanciers;
using GenieSoft.Application.Echeanciers.Commands.ModifierEcheancier;
using GenieSoft.Application.Echeanciers.Queries.ObtenirAssignationsParEleve;
using GenieSoft.Application.Echeanciers.Queries.ObtenirEcheanciers;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les échéanciers de paiement des frais scolaires pour les élèves.</summary>
[ApiController]
[Route("api/echeanciers")]
public sealed class EcheanciersController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="EcheanciersController"/>.</summary>
    public EcheanciersController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les échéanciers de l'établissement courant. Requiert la permission "echeancier.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des échéanciers correspondants.</returns>
    [HttpGet]
    [RequierPermission("echeancier.consulter")]
    public async Task<ActionResult<IReadOnlyList<EcheancierDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirEcheanciersQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouvel échéancier pour un élève. Retourne 404 si l'élève n'existe pas dans l'établissement courant. Requiert la permission "echeancier.creer".</summary>
    /// <param name="requete">Les données de l'échéancier à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'échéancier créé.</returns>
    [HttpPost]
    [RequierPermission("echeancier.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerEcheancierRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerEcheancierCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.TypeFraisId, requete.PeriodeFraisId, requete.MontantTotal, requete.Echeance,
            requete.MontantReduction, requete.MotifReduction, requete.AnneeScolaireId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie un échéancier existant — refusé s'il a déjà reçu un paiement, même partiel.
    /// Requiert la permission "echeancier.modifier".</summary>
    /// <param name="id">Identifiant de l'échéancier à modifier.</param>
    /// <param name="requete">Les nouvelles données de l'échéancier.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}")]
    [RequierPermission("echeancier.modifier")]
    public async Task<ActionResult> Modifier(Guid id, ModifierEcheancierRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierEcheancierCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.MontantTotal, requete.Echeance,
            requete.MontantReduction, requete.MotifReduction);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Assigne un même type de frais sur plusieurs périodes en une seule opération
    /// transactionnelle (Point 13.1 de l'audit) — remplace la répétition manuelle de
    /// <see cref="Creer"/> une fois par période. Requiert la même permission que la création
    /// simple ("echeancier.creer" — même opération, juste groupée).</summary>
    /// <param name="requete">Le type de frais, le montant, et la liste des périodes (chacune avec sa propre échéance).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("lot")]
    [RequierPermission("echeancier.creer")]
    public async Task<ActionResult<IReadOnlyList<Guid>>> CreerEnLot(CreerEcheanciersRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerEcheanciersCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.TypeFraisId, requete.MontantTotal,
            requete.Periodes.Select(p => new EcheancePeriodeItem(p.PeriodeFraisId, p.Echeance)).ToList(),
            requete.MontantReduction, requete.MotifReduction, requete.AnneeScolaireId);
        var ids = await _mediateur.Send(commande, ct);
        return Ok(ids);
    }

    /// <summary>Nombre d'assignations (échéanciers) de chaque élève ACTIF de l'établissement —
    /// 0 pour un élève n'ayant jamais reçu d'assignation (Point 13.2 de l'audit, traçabilité).
    /// Requiert la même permission que la consultation des échéanciers.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpGet("assignations-par-eleve")]
    [RequierPermission("echeancier.consulter")]
    public async Task<ActionResult<IReadOnlyList<AssignationEleveDto>>> ObtenirAssignationsParEleve(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirAssignationsParEleveQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }
}

/// <summary>Corps de la requête pour créer un échéancier.</summary>
/// <param name="EleveId">Identifiant de l'élève concerné.</param>
/// <param name="TypeFraisId">Identifiant du type de frais.</param>
/// <param name="PeriodeFraisId">Identifiant de la période de frais.</param>
/// <param name="MontantTotal">Montant total de l'échéancier.</param>
/// <param name="Echeance">Date d'échéance du paiement (optionnelle).</param>
/// <param name="MontantReduction">Montant de la réduction accordée (bourse, remise familiale…), 0 par défaut.</param>
/// <param name="MotifReduction">Motif de la réduction — obligatoire si MontantReduction est positif.</param>
/// <param name="AnneeScolaireId">Année scolaire du frais (RAPPORT.md §153) ; absente (ancien client) : l'année active de l'école.</param>
public sealed record CreerEcheancierRequeteApi(
    Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId, decimal MontantTotal, DateTime? Echeance,
    decimal MontantReduction = 0m, string? MotifReduction = null, Guid? AnneeScolaireId = null);

/// <summary>Corps de la requête pour modifier un échéancier.</summary>
/// <param name="MontantTotal">Nouveau montant total de l'échéancier.</param>
/// <param name="Echeance">Nouvelle date d'échéance du paiement (optionnelle).</param>
/// <param name="MontantReduction">Nouveau montant de la réduction accordée, 0 par défaut.</param>
/// <param name="MotifReduction">Motif de la réduction — obligatoire si MontantReduction est positif.</param>
public sealed record ModifierEcheancierRequeteApi(
    decimal MontantTotal, DateTime? Echeance, decimal MontantReduction = 0m, string? MotifReduction = null);

/// <summary>Une période sélectionnée pour l'assignation en lot, avec sa propre échéance.</summary>
/// <param name="PeriodeFraisId">Identifiant de la période de frais.</param>
/// <param name="Echeance">Date d'échéance propre à cette période (optionnelle).</param>
public sealed record PeriodeEcheanceRequeteApi(Guid PeriodeFraisId, DateTime? Echeance);

/// <summary>Corps de la requête pour assigner un type de frais sur plusieurs périodes en une fois.</summary>
/// <param name="EleveId">Identifiant de l'élève concerné.</param>
/// <param name="TypeFraisId">Identifiant du type de frais.</param>
/// <param name="MontantTotal">Montant total, identique pour chaque période.</param>
/// <param name="Periodes">Les périodes sélectionnées, chacune avec sa propre échéance.</param>
/// <param name="MontantReduction">Montant de la réduction accordée, 0 par défaut.</param>
/// <param name="MotifReduction">Motif de la réduction — obligatoire si MontantReduction est positif.</param>
/// <param name="AnneeScolaireId">Année scolaire du frais (RAPPORT.md §153) ; absente (ancien client) : l'année active de l'école.</param>
public sealed record CreerEcheanciersRequeteApi(
    Guid EleveId, Guid TypeFraisId, decimal MontantTotal, IReadOnlyList<PeriodeEcheanceRequeteApi> Periodes,
    decimal MontantReduction = 0m, string? MotifReduction = null, Guid? AnneeScolaireId = null);
