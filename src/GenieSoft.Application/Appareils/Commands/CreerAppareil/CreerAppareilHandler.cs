using GenieSoft.Domain.Entities;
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

        _appareils.Ajouter(appareil);
        await _uow.EnregistrerAsync(ct);

        return appareil.Id;
    }
}
