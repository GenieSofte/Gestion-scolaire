using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Inscriptions.Commands.CreerInscription;

public sealed class CreerInscriptionHandler : IRequestHandler<CreerInscriptionCommand, Guid>
{
    private readonly IInscriptionRepository _inscriptions;
    private readonly IEleveRepository _eleves;
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IClasseRepository _classes;
    private readonly IUnitOfWork _uow;

    public CreerInscriptionHandler(
        IInscriptionRepository inscriptions,
        IEleveRepository eleves,
        IAnneeScolaireRepository anneesScolaires,
        IClasseRepository classes,
        IUnitOfWork uow)
    {
        _inscriptions = inscriptions;
        _eleves = eleves;
        _anneesScolaires = anneesScolaires;
        _classes = classes;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerInscriptionCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire");

        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        // Travail 23 : la classe est de l'année de l'inscription.
        if (CoherenceLiens.Inscription(classe.AnneeScolaireId, request.AnneeScolaireId, classe.Nom) is { } refus)
            throw new ErreurValidationException([refus]);

        if (await _inscriptions.ExisteInscriptionPourAnneeAsync(request.EleveId, request.AnneeScolaireId, request.EtablissementId, ct))
            throw new InscriptionDejaExistanteException();

        var inscription = new Inscription(request.EtablissementId, request.EleveId, request.AnneeScolaireId, request.ClasseId, request.TypeInscription);

        _inscriptions.Ajouter(inscription);
        await _uow.EnregistrerAsync(ct);

        return inscription.Id;
    }
}
