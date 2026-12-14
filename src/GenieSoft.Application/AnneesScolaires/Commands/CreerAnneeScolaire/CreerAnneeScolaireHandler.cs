using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.CreerAnneeScolaire;

public sealed class CreerAnneeScolaireHandler : IRequestHandler<CreerAnneeScolaireCommand, Guid>
{
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IUnitOfWork _uow;
    private readonly IRegistreEntitesSynchronisables? _registre;

    public CreerAnneeScolaireHandler(IAnneeScolaireRepository anneesScolaires, IUnitOfWork uow, IRegistreEntitesSynchronisables? registre = null)
    {
        _anneesScolaires = anneesScolaires;
        _uow = uow;
        _registre = registre;
    }

    public async Task<Guid> Handle(CreerAnneeScolaireCommand request, CancellationToken ct)
    {
        // Mêmes règles que le poste (§96), appliquées ici contre TOUTES les années de l'école : un poste pas à jour ne crée plus de doublon.
        var existantes = await _anneesScolaires.ObtenirToutesAsync(request.EtablissementId, ct);
        ReglesAnneeScolaire.Valider(request.Libelle, request.DateDebut, request.DateFin, ReglesAnneeScolaire.Existantes(existantes),
            aujourdHui: DateTime.UtcNow).LeverSiInvalide();

        var id = AnneeScolaire.IdentifiantPour(request.EtablissementId, request.DateDebut, request.DateFin);
        if (_registre is not null && await _registre.ObtenirParIdAsync("anneescolaire", id, ct) is not null) id = Guid.NewGuid(); // une archivée la porte
        var anneeScolaire = new AnneeScolaire(request.EtablissementId, TexteNormalise.Nettoyer(request.Libelle), request.DateDebut, request.DateFin, id);

        _anneesScolaires.Ajouter(anneeScolaire);
        await _uow.EnregistrerAsync(ct);

        return anneeScolaire.Id;
    }
}
