using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CartesScolaires.Queries.VerifierCartePublique;

/// <summary>Le verdict de la page publique de vérification d'une carte (RAPPORT.md §232).</summary>
public enum EtatCartePublique
{
    Valide,

    /// <summary>Remplacée, déclarée perdue, ou l'élève n'est plus inscrit : la carte ne vaut plus.</summary>
    Annulee,

    /// <summary>L'année de la carte est terminée.</summary>
    Expiree,

    /// <summary>École ou code inconnus : carte pas encore envoyée par l'école, ou fausse.</summary>
    Introuvable,
}

/// <summary>Ce que montre la page publique : l'état, le code lu, l'heure de la vérification (heure du Niger), l'école (null si son code est
/// inconnu) et, pour une carte valide seulement, l'élève, sa classe, l'année et sa photo. <see cref="Annee"/> sert aussi à une carte expirée.</summary>
public sealed record CartePubliqueDto(
    EtatCartePublique Etat, string? Code, DateTime VerifieeLe, EcoleCarteLue? Ecole,
    string? Nom = null, string? Prenoms = null, string? Classe = null, string? Annee = null, byte[]? Photo = null);

/// <summary>La carte au lien « …/C/{CodeEcole}/{Code} » du QR ; saisie brute (casse, tiret ignorés).</summary>
public sealed record VerifierCartePubliqueQuery(string? CodeEcole, string? Code) : IRequest<CartePubliqueDto>;

public sealed class VerifierCartePubliqueHandler : IRequestHandler<VerifierCartePubliqueQuery, CartePubliqueDto>
{
    private readonly ICartesScolairesRepository _cartes;
    private readonly IDateTimeProvider _horloge;

    public VerifierCartePubliqueHandler(ICartesScolairesRepository cartes, IDateTimeProvider horloge)
    {
        _cartes = cartes;
        _horloge = horloge;
    }

    public async Task<CartePubliqueDto> Handle(VerifierCartePubliqueQuery request, CancellationToken ct)
    {
        // shortcut: heure du Niger (UTC+1, sans heure d'été) pour toutes les écoles ; prendre le fuseau du pays de l'école quand une école hors
        // Niger arrivera.
        var maintenant = _horloge.Maintenant.AddHours(1);
        var codeEcole = (request.CodeEcole ?? string.Empty).Trim().ToUpperInvariant();
        var code = CodeVerificationCarte.LireCode(request.Code);
        var lue = code is not null && CodeVerificationCarte.EstCode(codeEcole, CodeVerificationCarte.LongueurCodeEcole)
            ? await _cartes.LirePourVerificationAsync(codeEcole, code, ct)
            : null;
        var verdict = new CartePubliqueDto(EtatCartePublique.Introuvable, code, maintenant, lue?.Ecole);

        if (lue?.Carte is not { } carte) return verdict;
        // Plus valable : la page ne dit alors rien de l'élève (ni photo ni nom), pour qu'une carte perdue n'expose pas son porteur.
        if (carte.Statut != StatutCarteScolaire.Valable || !carte.EleveActif || carte.Classe is null)
            return verdict with { Etat = EtatCartePublique.Annulee };
        if (maintenant.Date > carte.FinAnnee.Date) return verdict with { Etat = EtatCartePublique.Expiree, Annee = carte.Annee };

        return verdict with
        {
            Etat = EtatCartePublique.Valide, Nom = carte.Nom, Prenoms = carte.Prenom, Classe = carte.Classe, Annee = carte.Annee, Photo = carte.Photo,
        };
    }
}
