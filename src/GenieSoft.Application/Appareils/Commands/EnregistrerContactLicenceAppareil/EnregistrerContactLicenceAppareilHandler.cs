using GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Commands.EnregistrerContactLicenceAppareil;

/// <summary>Enregistre ou met à jour le contact d'un appareil (identifiant, nom, type,
/// empreinte matérielle) ET renvoie son statut de licence en un seul aller-retour —
/// appelé à CHAQUE connexion (pas seulement la première) par ConnexionViewModel (Task 16),
/// pour s'auto-réparer si l'appareil n'a jamais été vu par le serveur (première
/// installation, fichier local perdu...) plutôt que de se bloquer sans jamais pouvoir se
/// déclarer — corrige C1/C2 de la revue finale du 2026-10-13. Idempotent, même
/// raisonnement que CreerAppareilHandler (Task 3), dont celui-ci duplique volontairement
/// la logique d'upsert pour ne pas changer la signature du endpoint existant
/// POST /api/appareils (toujours utilisé par MoteurSynchronisation).</summary>
public sealed class EnregistrerContactLicenceAppareilHandler
    : IRequestHandler<EnregistrerContactLicenceAppareilCommand, StatutLicenceAppareilDto>
{
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public EnregistrerContactLicenceAppareilHandler(IAppareilRepository appareils, IUnitOfWork uow)
    {
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<StatutLicenceAppareilDto> Handle(EnregistrerContactLicenceAppareilCommand request, CancellationToken ct)
    {
        var maintenant = DateTime.UtcNow;
        var appareil = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);

        if (appareil is null)
        {
            appareil = new Appareil(request.AppareilId, request.EtablissementId, request.NomAppareil, request.TypeAppareil);
            appareil.EnregistrerContact(request.EmpreinteMaterielle ?? string.Empty, maintenant);
            _appareils.Ajouter(appareil);
        }
        else
        {
            appareil.EnregistrerContact(request.EmpreinteMaterielle ?? string.Empty, maintenant);
        }

        await _uow.EnregistrerAsync(ct);

        var (statut, bloque) = appareil.EvaluerLicencePour(request.EmpreinteMaterielle, maintenant, LicenceAppareilConstantes.DelaiDeGrace);
        return new StatutLicenceAppareilDto(statut, bloque);
    }
}
