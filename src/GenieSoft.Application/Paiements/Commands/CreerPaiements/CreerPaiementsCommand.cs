using MediatR;

namespace GenieSoft.Application.Paiements.Commands.CreerPaiements;

/// <summary>Un paiement à enregistrer pour un échéancier donné — chaque ligne
/// reste liée à EXACTEMENT un échéancier (jamais un paiement à cheval sur
/// plusieurs, voir Paiement.cs) et porte son propre numéro de reçu (un reçu
/// par paiement, voir Recu.cs), comme pour un paiement enregistré seul.</summary>
public sealed record PaiementLigneItem(
    Guid EcheancierId, decimal Montant, string NumeroRecu, string? ReferenceTransaction = null, string? MotifRecu = null);

/// <summary>Enregistre plusieurs paiements (un par échéancier sélectionné) en
/// une seule opération transactionnelle (Point 13.1 de l'audit) — remplace la
/// répétition manuelle de <see cref="GenieSoft.Application.Paiements.Commands.CreerPaiement.CreerPaiementCommand"/>
/// une fois par échéancier. Tous les échéanciers doivent appartenir au même
/// élève (même raisonnement que la modale "Enregistrer un paiement" : un seul
/// élève à la fois).</summary>
public sealed record CreerPaiementsCommand(
    Guid EtablissementId, Guid EleveId, Guid ModePaiementId, DateTime DatePaiement,
    IReadOnlyList<PaiementLigneItem> Lignes, Guid? EnregistrePar = null) : IRequest<IReadOnlyList<Guid>>;
