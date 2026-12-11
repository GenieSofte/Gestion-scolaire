using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Etablissements.Queries.ObtenirEtablissement;

public sealed class ObtenirEtablissementHandler : IRequestHandler<ObtenirEtablissementQuery, EtablissementDto>
{
    private readonly IEtablissementRepository _etablissements;

    public ObtenirEtablissementHandler(IEtablissementRepository etablissements) => _etablissements = etablissements;

    public async Task<EtablissementDto> Handle(ObtenirEtablissementQuery request, CancellationToken ct)
    {
        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct);
        if (etablissement is null)
            throw new RessourceReferenceeIntrouvableException("établissement");

        return new EtablissementDto(
            etablissement.Id, etablissement.Nom, etablissement.Secteur, etablissement.Ville, etablissement.Region,
            etablissement.Telephone, etablissement.Email, etablissement.LogoUrl, etablissement.NomSignataire,
            etablissement.FonctionSignataire, etablissement.NumeroAgrement,
            etablissement.SeuilMoyennePassage, etablissement.DelaiJustificationAbsenceJours, etablissement.CapaciteMaxClasse,
            etablissement.BlocageBulletinSiImpaye, etablissement.GenerationMatriculeAutomatique,
            etablissement.NomPays, etablissement.ListeRegionsPays, etablissement.CouleursDrapeau,
            etablissement.LibelleDirectionRegionalePays, etablissement.IntituleEtat, etablissement.DeviseNationale,
            etablissement.MinistereGeneral, etablissement.MinistereProfessionnel, etablissement.DirectionRegionale,
            etablissement.CouleurCarte, etablissement.SignatureNumeriqueCarte, etablissement.LogoCarteEnTete);
    }
}
