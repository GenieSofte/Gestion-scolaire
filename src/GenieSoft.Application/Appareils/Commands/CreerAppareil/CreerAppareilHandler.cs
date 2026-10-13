using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Commands.CreerAppareil;

public sealed class CreerAppareilHandler : IRequestHandler<CreerAppareilCommand, Guid>
{
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public CreerAppareilHandler(IAppareilRepository appareils, IUnitOfWork uow)
    {
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerAppareilCommand request, CancellationToken ct)
    {
        // Idempotent : le client appelle cet endpoint à chaque cycle de synchronisation (jamais
        // seulement à la première fois), pour s'auto-réparer si son état local "déjà enregistré"
        // a été perdu (réinstallation, fichier local supprimé...). Un second appel avec le même
        // AppareilId ne doit jamais échouer ni dupliquer la ligne.
        var maintenant = DateTime.UtcNow;

        var existant = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);
        if (existant is not null)
        {
            var empreinteAvant = existant.EmpreinteMaterielle;
            var empreinteSecondaireAvant = existant.EmpreinteSecondaire;
            existant.EnregistrerContact(request.EmpreinteMaterielle ?? string.Empty, maintenant);
            if (existant.EmpreinteMaterielle != empreinteAvant || existant.EmpreinteSecondaire != empreinteSecondaireAvant)
            {
                await _uow.EnregistrerAsync(ct);
            }
            return existant.Id;
        }

        var appareil = new Appareil(request.AppareilId, request.EtablissementId, request.NomAppareil, request.TypeAppareil);
        appareil.EnregistrerContact(request.EmpreinteMaterielle ?? string.Empty, maintenant);

        // Corrige Critique #2 (2e revue finale du 2026-10-13) : un AppareilId qui change
        // (fichier appareil-id.txt supprimé, réinstallation...) ne doit pas faire repartir la
        // même machine physique sur un cycle EnAttente/72h frais si cette empreinte était
        // déjà connue — Refuse doit rester permanent, Autorise doit rester acquis.
        if (!string.IsNullOrWhiteSpace(request.EmpreinteMaterielle))
        {
            var precedent = await _appareils.ObtenirParEmpreinteAsync(request.EtablissementId, request.EmpreinteMaterielle, appareil.Id, ct);
            if (precedent is not null)
            {
                var statutPrecedent = precedent.EmpreinteMaterielle == request.EmpreinteMaterielle ? precedent.StatutLicence : precedent.StatutSecondaire;
                if (statutPrecedent == StatutLicenceAppareil.Refuse)
                {
                    appareil.Refuser(maintenant);
                }
                else if (statutPrecedent == StatutLicenceAppareil.Autorise)
                {
                    appareil.Valider(maintenant);
                }
                // sinon (EnAttente) : reste EnAttente avec son propre délai de grâce frais — un
                // nouvel AppareilId pour une empreinte qui était déjà simplement "en attente" ne
                // raccourcit ni n'allonge rien, il n'y a pas d'état plus sévère à hériter.
            }
        }

        _appareils.Ajouter(appareil);
        await _uow.EnregistrerAsync(ct);

        return appareil.Id;
    }
}
