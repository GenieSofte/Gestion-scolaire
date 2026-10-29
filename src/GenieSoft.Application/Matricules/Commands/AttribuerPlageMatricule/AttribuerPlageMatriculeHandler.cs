using System.Globalization;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Matricules.Commands.AttribuerPlageMatricule;

/// <summary>
/// Attribue la plage suivante (RAPPORT.md §139) : elle commence après la dernière plage du compteur, et jamais avant le premier numéro choisi
/// par l'école. La première plage verrouille le mode automatique : l'école ne peut plus revenir à la saisie manuelle.
/// </summary>
public sealed class AttribuerPlageMatriculeHandler : IRequestHandler<AttribuerPlageMatriculeCommand, PlageMatriculeDto>
{
    private readonly IEtablissementRepository _etablissements;
    private readonly IPlageMatriculeRepository _plages;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public AttribuerPlageMatriculeHandler(
        IEtablissementRepository etablissements, IPlageMatriculeRepository plages, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _etablissements = etablissements;
        _plages = plages;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<PlageMatriculeDto> Handle(AttribuerPlageMatriculeCommand request, CancellationToken ct)
    {
        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("établissement");

        if (!etablissement.GenerationMatriculeAutomatique)
            throw new DomainException("La numérotation automatique des matricules n'est pas activée pour cet établissement.");
        if (request.AppareilId == Guid.Empty)
            throw new DomainException("Le poste qui demande des matricules est inconnu.");
        if (request.DemandeId == Guid.Empty)
            throw new DomainException("La demande de matricules n'a pas d'identifiant : mettez le poste à jour.");

        // Idempotence (RAPPORT.md §141) : une réponse perdue puis une nouvelle tentative ne gaspillent pas une seconde plage.
        if (await _plages.ObtenirParDemandeAsync(request.EtablissementId, request.DemandeId, ct) is { } dejaAttribuee)
        {
            if (dejaAttribuee.AppareilId != request.AppareilId || dejaAttribuee.Cle != request.Cle)
                throw new DomainException("Cette demande de matricules a déjà servi à un autre poste ou à un autre compteur.");
            return new PlageMatriculeDto(dejaAttribuee.Cle, dejaAttribuee.Debut, dejaAttribuee.Fin);
        }

        ValiderCle(etablissement.FormatMatricule, request.Cle, _horloge.Maintenant);

        var dernier = await _plages.DernierNumeroAsync(request.EtablissementId, request.Cle, ct);
        var debut = Math.Max((dernier ?? 0) + 1, etablissement.MatriculeNumeroDepart);
        var fin = debut + ReglesMatricule.TaillePlage - 1;

        var maintenant = _horloge.Maintenant;
        _plages.Ajouter(new PlageMatricule(request.EtablissementId, request.AppareilId, request.Cle, debut, fin, maintenant, request.DemandeId));
        etablissement.VerrouillerMatriculeAutomatique(maintenant);
        await _uow.EnregistrerAsync(ct);

        return new PlageMatriculeDto(request.Cle, debut, fin);
    }

    /// <summary>Le compteur demandé doit correspondre au modèle : « global », ou une année plausible quand le compteur repart chaque année.</summary>
    private static void ValiderCle(FormatMatricule format, string cle, DateTime maintenant)
    {
        var attendueGlobale = ReglesMatricule.Cle(format, 0) == ReglesMatricule.CleGlobale;
        var valide = attendueGlobale
            ? cle == ReglesMatricule.CleGlobale
            : int.TryParse(cle, NumberStyles.None, CultureInfo.InvariantCulture, out var annee) && Math.Abs(annee - maintenant.Year) <= 1;
        if (!valide)
            throw new DomainException("Le compteur de matricules demandé ne correspond pas au modèle de l'établissement : synchronisez le poste, puis réessayez.");
    }
}
