using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Rattachement.Queries.TrouverEtablissementParCode;

/// <summary>Ce qu'un poste neuf apprend de son école avant de s'y rattacher : de quoi demander « est-ce bien votre école ? », rien de plus.</summary>
public sealed record EtablissementRattachementDto(Guid EtablissementId, string Nom, string? Ville);

/// <summary>L'école dont le code de rattachement est <paramref name="Code"/> (saisie brute : casse, espaces et tiret ignorés), ou null.</summary>
public sealed record TrouverEtablissementParCodeQuery(string? Code) : IRequest<EtablissementRattachementDto?>;

public sealed class TrouverEtablissementParCodeHandler : IRequestHandler<TrouverEtablissementParCodeQuery, EtablissementRattachementDto?>
{
    private readonly ICodeRattachementRepository _codes;
    private readonly IEtablissementRepository _etablissements;

    public TrouverEtablissementParCodeHandler(ICodeRattachementRepository codes, IEtablissementRepository etablissements)
    {
        _codes = codes;
        _etablissements = etablissements;
    }

    public async Task<EtablissementRattachementDto?> Handle(TrouverEtablissementParCodeQuery request, CancellationToken ct)
    {
        var code = ReglesCodeRattachement.Normaliser(request.Code);
        if (!ReglesCodeRattachement.EstBienForme(code))
            return null;

        var rattachement = await _codes.ObtenirParCodeAsync(code, ct);
        if (rattachement is null)
            return null;

        // Une école supprimée ne reçoit plus de poste ; une école suspendue, si : l'écran de connexion dira la suspension.
        var etablissement = await _etablissements.ObtenirParIdAsync(rattachement.EtablissementId, ct);
        return etablissement is null || etablissement.EstSupprime
            ? null
            : new EtablissementRattachementDto(etablissement.Id, etablissement.Nom, etablissement.Ville);
    }
}
