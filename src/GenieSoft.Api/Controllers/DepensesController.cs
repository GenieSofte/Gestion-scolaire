using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Depenses.Commands.AnnulerDepense;
using GenieSoft.Application.Depenses.Commands.CreerDepense;
using GenieSoft.Application.Depenses.Queries.ObtenirDepenses;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les dépenses de l'établissement (eau, électricité, travaux, fournitures…).</summary>
[ApiController]
[Route("api/depenses")]
public sealed class DepensesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Construit le contrôleur avec ses dépendances injectées.</summary>
    public DepensesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les dépenses de l'établissement courant. Requiert la permission "depense.consulter".</summary>
    [HttpGet]
    [RequierPermission("depense.consulter")]
    public async Task<ActionResult<IReadOnlyList<DepenseDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirDepensesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une nouvelle dépense. Requiert la permission "depense.creer".</summary>
    [HttpPost]
    [RequierPermission("depense.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerDepenseRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerDepenseCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.CategorieDepenseId, requete.ModePaiementId, requete.Montant,
            requete.DateDepense, requete.Fournisseur, requete.ReferenceFacture, requete.CheminJustificatif, requete.Description,
            _utilisateurCourant.UtilisateurId, requete.EnseignantId, requete.MoisPaye, requete.NombreHeures);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Annule une dépense enregistrée par erreur, avec motif obligatoire (traçabilité comptable — jamais de suppression physique). Requiert la permission "depense.annuler".</summary>
    [HttpPost("{id:guid}/annuler")]
    [RequierPermission("depense.annuler")]
    public async Task<IActionResult> Annuler(Guid id, AnnulerDepenseRequeteApi requete, CancellationToken ct)
    {
        var commande = new AnnulerDepenseCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.MotifAnnulation, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une dépense.</summary>
/// <param name="CategorieDepenseId">Catégorie de la dépense (eau, électricité, travaux…).</param>
/// <param name="ModePaiementId">Mode de paiement utilisé.</param>
/// <param name="Montant">Montant de la dépense.</param>
/// <param name="DateDepense">Date à laquelle la dépense a eu lieu.</param>
/// <param name="Fournisseur">Fournisseur ou bénéficiaire payé.</param>
/// <param name="ReferenceFacture">Référence de la facture du fournisseur (optionnel).</param>
/// <param name="CheminJustificatif">Chemin du fichier justificatif (optionnel).</param>
/// <param name="Description">Description ou motif libre (optionnel).</param>
/// <param name="EnseignantId">Enseignant payé, pour la catégorie « Salaires des enseignants » seulement.</param>
/// <param name="MoisPaye">Premier jour du mois payé (UTC), obligatoire pour un salaire.</param>
/// <param name="NombreHeures">Heures payées, pour un salaire horaire (0 à 400).</param>
public sealed record CreerDepenseRequeteApi(
    Guid CategorieDepenseId, Guid ModePaiementId, decimal Montant, DateTime DateDepense,
    string Fournisseur, string? ReferenceFacture, string? CheminJustificatif, string? Description,
    Guid? EnseignantId = null, DateTime? MoisPaye = null, decimal? NombreHeures = null);

/// <summary>Corps de la requête pour annuler une dépense.</summary>
/// <param name="MotifAnnulation">Motif de l'annulation (obligatoire).</param>
public sealed record AnnulerDepenseRequeteApi(string MotifAnnulation);
