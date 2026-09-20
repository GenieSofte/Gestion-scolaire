using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.ModifierIdentiteEtablissement;

public sealed record ModifierIdentiteEtablissementCommand(
    Guid EtablissementId, string Nom, string? Ville, string? Region, string? Telephone, string? Email,
    string? LogoUrl, string? NomSignataire, string? FonctionSignataire, string? NumeroAgrement) : IRequest<Unit>;
