using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.ModifierIdentiteEtablissement;

/// <summary>Sans <paramref name="Mentions"/>, les mentions officielles de l'établissement restent inchangées ; sans
/// <paramref name="CouleurCarte"/>, la couleur de la carte scolaire aussi (RAPPORT.md §127.6-B).</summary>
public sealed record ModifierIdentiteEtablissementCommand(
    Guid EtablissementId, string Nom, string? Ville, string? Region, string? Telephone, string? Email,
    string? LogoUrl, string? NomSignataire, string? FonctionSignataire, string? NumeroAgrement,
    MentionsOfficiellesEtablissement? Mentions = null, string? CouleurCarte = null, bool? LogoCarteEnTete = null) : IRequest<Unit>;

/// <summary>En-tête officiel des documents de l'école (RAPPORT.md §127.10) : préremplies depuis la fiche du pays, puis
/// modifiables par l'école.</summary>
public sealed record MentionsOfficiellesEtablissement(
    string IntituleEtat, string? DeviseNationale, string? MinistereGeneral, string? MinistereProfessionnel, string? DirectionRegionale);
