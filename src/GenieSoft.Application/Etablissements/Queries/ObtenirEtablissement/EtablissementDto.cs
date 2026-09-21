using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Etablissements.Queries.ObtenirEtablissement;

public sealed record EtablissementDto(
    Guid Id, string Nom, Secteur Secteur, string? Ville, string? Region, string? Telephone, string? Email,
    string? LogoUrl, string? NomSignataire, string? FonctionSignataire, string? NumeroAgrement,
    decimal SeuilMoyennePassage, int DelaiJustificationAbsenceJours, int CapaciteMaxClasse,
    bool BlocageBulletinSiImpaye, bool GenerationMatriculeAutomatique);
