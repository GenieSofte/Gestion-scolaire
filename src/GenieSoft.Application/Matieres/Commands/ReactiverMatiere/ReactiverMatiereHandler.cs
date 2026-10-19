using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Matieres.Commands.ReactiverMatiere;

/// <summary>Annule un archivage de matière (Point 10.1 de l'audit, mécanisme transverse
/// Archiver/Réactiver) — symétrique d'<see cref="GenieSoft.Application.Matieres.Commands.ArchiverMatiere.ArchiverMatiereHandler"/>,
/// réutilise la même permission "matiere.archiver" (même convention que ReactiverClasse/
/// ReactiverNiveauClasse : aucun rôle ne détient de permission "matiere.reactiver" séparée).
/// Jusqu'ici l'archivage de Matière était conçu comme une suppression logique définitive,
/// documenté comme tel dans MatieresFicheViewModel.cs — aucune commande de réactivation
/// n'existait à aucun niveau (Application/Api/Client).</summary>
public sealed class ReactiverMatiereHandler : IRequestHandler<ReactiverMatiereCommand, Unit>
{
    private readonly IMatiereRepository _matieres;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ReactiverMatiereHandler(IMatiereRepository matieres, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _matieres = matieres;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ReactiverMatiereCommand request, CancellationToken ct)
    {
        var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId, request.EtablissementId, ct);
        if (matiere is null)
            throw new RessourceReferenceeIntrouvableException("matiere");

        matiere.Restaurer(_horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
