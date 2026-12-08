using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.ChangerStatutAnneeScolaire;

/// <summary>Travail 12a : ce qu'on fait d'une année.</summary>
public enum ActionAnneeScolaire { Ouvrir, Cloturer, Rouvrir }

/// <summary>Travail 12a : ouvrir, clôturer ou rouvrir une année ; journalisé. Rouvrir (Travail 24) : motif ET mot de passe retapé.</summary>
public sealed record ChangerStatutAnneeScolaireCommand(
    Guid EtablissementId, Guid AnneeScolaireId, ActionAnneeScolaire Action, string? Motif, Guid? UtilisateurId, string? MotDePasse = null) : IRequest<Unit>;
