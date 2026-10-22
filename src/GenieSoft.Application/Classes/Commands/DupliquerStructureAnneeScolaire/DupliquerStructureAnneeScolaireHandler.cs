using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Classes.Commands.DupliquerStructureAnneeScolaire;

public sealed class DupliquerStructureAnneeScolaireHandler : IRequestHandler<DupliquerStructureAnneeScolaireCommand, IReadOnlyList<Guid>>
{
    private readonly IClasseRepository _classes;
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IAffectationEnseignantRepository _affectations;
    private readonly IUnitOfWork _uow;

    public DupliquerStructureAnneeScolaireHandler(
        IClasseRepository classes, IAnneeScolaireRepository anneesScolaires,
        IAffectationEnseignantRepository affectations, IUnitOfWork uow)
    {
        _classes = classes;
        _anneesScolaires = anneesScolaires;
        _affectations = affectations;
        _uow = uow;
    }

    public async Task<IReadOnlyList<Guid>> Handle(DupliquerStructureAnneeScolaireCommand request, CancellationToken ct)
    {
        if (await _anneesScolaires.ObtenirParIdAsync(request.AnneeSourceId, request.EtablissementId, ct) is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire source");
        if (await _anneesScolaires.ObtenirParIdAsync(request.AnneeCibleId, request.EtablissementId, ct) is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire cible");

        var toutesLesClasses = await _classes.ObtenirToutesAsync(request.EtablissementId, ct);
        var classesSource = toutesLesClasses.Where(c => c.AnneeScolaireId == request.AnneeSourceId && !c.EstSupprime).ToList();
        if (classesSource.Count == 0)
            throw new ErreurValidationException(["Aucune classe active à dupliquer pour l'année scolaire source."]);

        // Anti-doublon (recommandation de l'audit) : une classe de l'année source dont le nom
        // existe déjà dans l'année cible est ignorée plutôt que recréée — rejouer cette
        // opération après une première duplication partielle (ou complète) reste donc sûr,
        // au lieu de produire des classes littéralement dupliquées.
        var nomsDejaPresentsDansCible = toutesLesClasses
            .Where(c => c.AnneeScolaireId == request.AnneeCibleId)
            .Select(c => c.Nom)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Seules les affectations TITULAIRES sont recopiées (périmètre explicite de l'audit,
        // §7.4 : "classes + leurs affectations titulaires") — pas l'ensemble des matières
        // enseignées (Point 7.2), qui resteront à réassigner manuellement dans la nouvelle
        // année, exactement comme pour une classe créée à la main.
        var titulairesParClasseSource = (await _affectations.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(a => a.ProfesseurPrincipal && a.AnneeScolaireId == request.AnneeSourceId)
            .GroupBy(a => a.ClasseId)
            .ToDictionary(g => g.Key, g => g.First());

        var idsCrees = new List<Guid>();
        foreach (var classeSource in classesSource)
        {
            if (nomsDejaPresentsDansCible.Contains(classeSource.Nom))
                continue;

            var nouvelleClasse = new Classe(
                request.EtablissementId, classeSource.Nom, classeSource.NiveauClasseId, request.AnneeCibleId,
                classeSource.Cycle, classeSource.TypeEnseignement, classeSource.FiliereId, classeSource.Capacite, classeSource.Salle);
            _classes.Ajouter(nouvelleClasse);
            idsCrees.Add(nouvelleClasse.Id);

            if (titulairesParClasseSource.TryGetValue(classeSource.Id, out var titulaire))
            {
                var nouvelleAffectation = new AffectationEnseignant(
                    request.EtablissementId, titulaire.EnseignantId, nouvelleClasse.Id, titulaire.MatiereId, request.AnneeCibleId,
                    titulaire.Coefficient, titulaire.HeuresParSemaine, professeurPrincipal: true);
                _affectations.Ajouter(nouvelleAffectation);
            }
        }

        if (idsCrees.Count == 0)
            throw new ErreurValidationException(["Toutes les classes de l'année source existent déjà dans l'année cible — rien à dupliquer."]);

        await _uow.EnregistrerAsync(ct);
        return idsCrees;
    }
}
