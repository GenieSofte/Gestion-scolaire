using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.ChangerStatutAnneeScolaire;

/// <summary>Travail 12a : ce qu'on fait d'une année.</summary>
public enum ActionAnneeScolaire { Ouvrir, Cloturer, Rouvrir }

/// <summary>Travail 12a : ouvrir, clôturer ou rouvrir (motif obligatoire) une année ; journalisé.</summary>
public sealed record ChangerStatutAnneeScolaireCommand(
    Guid EtablissementId, Guid AnneeScolaireId, ActionAnneeScolaire Action, string? Motif, Guid? UtilisateurId) : IRequest<Unit>;
