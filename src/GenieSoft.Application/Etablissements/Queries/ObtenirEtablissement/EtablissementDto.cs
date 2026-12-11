using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Etablissements.Queries.ObtenirEtablissement;

public sealed record EtablissementDto(
    Guid Id, string Nom, Secteur Secteur, string? Ville, string? Region, string? Telephone, string? Email,
    string? LogoUrl, string? NomSignataire, string? FonctionSignataire, string? NumeroAgrement,
    decimal SeuilMoyennePassage, int DelaiJustificationAbsenceJours, int CapaciteMaxClasse,
    bool BlocageBulletinSiImpaye, bool GenerationMatriculeAutomatique,
    string? NomPays = null, IReadOnlyList<string>? RegionsPays = null, string? CouleursDrapeau = null,
    string? LibelleDirectionRegionalePays = null, string? IntituleEtat = null, string? DeviseNationale = null,
    string? MinistereGeneral = null, string? MinistereProfessionnel = null, string? DirectionRegionale = null,
    string? CouleurCarte = null,
    bool SignatureNumeriqueCarte = false,
    bool LogoCarteEnTete = false);
