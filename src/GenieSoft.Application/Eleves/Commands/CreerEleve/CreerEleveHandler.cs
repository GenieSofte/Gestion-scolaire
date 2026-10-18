using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Eleves.Commands.CreerEleve;

public sealed class CreerEleveHandler : IRequestHandler<CreerEleveCommand, Guid>
{
    private readonly IEleveRepository _eleves;
    private readonly IStatutEleveRepository _statutsEleves;
    private readonly IUnitOfWork _uow;

    public CreerEleveHandler(IEleveRepository eleves, IStatutEleveRepository statutsEleves, IUnitOfWork uow)
    {
        _eleves = eleves;
        _statutsEleves = statutsEleves;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerEleveCommand request, CancellationToken ct)
    {
        var statutEleve = await _statutsEleves.ObtenirParIdAsync(request.StatutEleveId, ct);
        if (statutEleve is null || (!statutEleve.Systeme && statutEleve.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("statut élève");

        var eleve = new Eleve(
            request.EtablissementId,
            request.NumeroMatricule,
            request.Prenom,
            request.Nom,
            request.DateNaissance,
            request.StatutEleveId,
            request.Sexe,
            request.LieuNaissance,
            request.EtablissementPrecedent,
            request.PhotoNomFichier,
            request.Adresse);

        _eleves.Ajouter(eleve);
        await _uow.EnregistrerAsync(ct);

        return eleve.Id;
    }
}
