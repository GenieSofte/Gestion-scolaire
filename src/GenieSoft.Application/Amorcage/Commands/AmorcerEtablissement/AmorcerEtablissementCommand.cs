using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;

public sealed record AmorcerEtablissementCommand(
    string CodePays,
    string NomEtablissement,
    Secteur Secteur,
    string NomUtilisateurAdmin,
    string MotDePasseAdmin,
    string NomCompletAdmin) : IRequest<AmorcerEtablissementResult>;

/// <param name="CodeRattachement">Code à saisir sur les postes de l'école au premier lancement (2026-10-28) ; null pour un appelant plus ancien.</param>
public sealed record AmorcerEtablissementResult(Guid EtablissementId, Guid UtilisateurId, string? CodeRattachement = null);
