using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Bulletins.Commands.GenererBulletins;

public sealed class GenererBulletinsHandler : IRequestHandler<GenererBulletinsCommand, Unit>
{
    private readonly IClasseRepository _classes;
    private readonly IPeriodeNotationRepository _periodes;
    private readonly IInscriptionRepository _inscriptions;
    private readonly ISynthesePeriodeEleveRepository _synthesesPeriode;
    private readonly IMatiereRepository _matieres;
    private readonly IAffectationEnseignantRepository _affectations;
    private readonly IEnseignantRepository _enseignants;
    private readonly ICoefficientMatiereRepository _coefficients;
    private readonly IGabaritBulletinRepository _gabarits;
    private readonly INiveauClasseRepository _niveaux;
    private readonly IBulletinRepository _bulletins;
    private readonly ILigneBulletinRepository _lignesBulletin;
    private readonly ISyntheseBulletinRepository _synthesesBulletin;
    private readonly IUnitOfWork _uow;

    public GenererBulletinsHandler(
        IClasseRepository classes, IPeriodeNotationRepository periodes, IInscriptionRepository inscriptions,
        ISynthesePeriodeEleveRepository synthesesPeriode, IMatiereRepository matieres, IAffectationEnseignantRepository affectations,
        IEnseignantRepository enseignants, ICoefficientMatiereRepository coefficients, IGabaritBulletinRepository gabarits,
        IBulletinRepository bulletins, ILigneBulletinRepository lignesBulletin, ISyntheseBulletinRepository synthesesBulletin,
        IUnitOfWork uow, INiveauClasseRepository niveaux)
    {
        _niveaux = niveaux;
        _classes = classes;
        _periodes = periodes;
        _inscriptions = inscriptions;
        _synthesesPeriode = synthesesPeriode;
        _matieres = matieres;
        _affectations = affectations;
        _enseignants = enseignants;
        _coefficients = coefficients;
        _gabarits = gabarits;
        _bulletins = bulletins;
        _lignesBulletin = lignesBulletin;
        _synthesesBulletin = synthesesBulletin;
        _uow = uow;
    }

    public async Task<Unit> Handle(GenererBulletinsCommand request, CancellationToken ct)
    {
        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        var periode = await _periodes.ObtenirParIdAsync(request.PeriodeId, request.EtablissementId, ct);
        if (periode is null)
            throw new RessourceReferenceeIntrouvableException("période de notation");

        var syntheses = (await _synthesesPeriode.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(s => s.ClasseId == request.ClasseId && s.PeriodeId == request.PeriodeId)
            .ToList();
        if (syntheses.Count == 0)
            throw new ErreurValidationException(new[]
            {
                "Aucune synthèse de période n'existe pour cette classe et cette période. Générez-les d'abord (POST /api/syntheses-periode/generer)."
            });

        // Le modèle du niveau de la classe, sinon celui de l'établissement, sinon celui de GénieSchool (RAPPORT.md §119).
        var niveau = await _niveaux.ObtenirParIdAsync(classe.NiveauClasseId, request.EtablissementId, ct);
        var gabarits = await _gabarits.ObtenirTousAsync(request.EtablissementId, ct);
        var gabarit = ChoixModeleBulletin.Resoudre(
            niveau?.ModeleBulletinId, request.EtablissementId,
            gabarits.Select(g => new ModeleCandidat(g.Id, g.Famille, g.Version, g.Systeme, g.EtablissementId, g.ParDefaut, g.Archive, g.DefinitionTypee)));

        var roster = (await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(i => i.ClasseId == request.ClasseId)
            .GroupBy(i => i.EleveId)
            .Select(g => g.First())
            .ToList();

        var moyennesParEleveEtMatiere = syntheses.ToDictionary(
            s => s.EleveId,
            s => (IReadOnlyDictionary<Guid, decimal>)(string.IsNullOrEmpty(s.MoyennesMatieres)
                ? new Dictionary<Guid, decimal>()
                : JsonSerializer.Deserialize<Dictionary<Guid, decimal>>(s.MoyennesMatieres)!));

        var lignesCalculeesParEleve = BulletinCalculateur.CalculerLignesParMatiere(moyennesParEleveEtMatiere);
        var moyenneClasseGenerale = BulletinCalculateur.CalculerMoyenneClasseGenerale(syntheses.Select(s => s.MoyenneGenerale).ToList());

        var matieresParId = (await _matieres.ObtenirToutesAsync(request.EtablissementId, ct)).ToDictionary(m => m.Id);
        var affectationsParMatiere = (await _affectations.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(a => a.ClasseId == request.ClasseId && a.AnneeScolaireId == classe.AnneeScolaireId)
            .GroupBy(a => a.MatiereId)
            .ToDictionary(g => g.Key, g => g.First());
        var enseignantsParId = (await _enseignants.ObtenirTousAsync(request.EtablissementId, ct)).ToDictionary(e => e.Id);
        var coefficientsParMatiere = (await _coefficients.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(c => c.NiveauClasseId == classe.NiveauClasseId && c.AnneeScolaireId == classe.AnneeScolaireId)
            .ToDictionary(c => c.MatiereId, c => c.Coefficient);

        // Coefficient manquant : refusé avec le nom des matières, jamais 1 en silence (RAPPORT.md §114, F5).
        var matieresSansCoefficient = lignesCalculeesParEleve.Values
            .SelectMany(l => l.Select(x => x.MatiereId))
            .Distinct()
            .Where(m => !coefficientsParMatiere.ContainsKey(m))
            .Select(m => matieresParId.TryGetValue(m, out var matiere) ? $"« {matiere.Nom} »" : "une matière supprimée")
            .OrderBy(n => n, StringComparer.CurrentCulture)
            .ToList();
        if (matieresSansCoefficient.Count > 0)
            throw new ErreurValidationException(new[]
            {
                $"Le coefficient n'est pas défini pour le niveau de cette classe : {string.Join(", ", matieresSansCoefficient)}. "
                + "Renseignez-le dans les coefficients des matières, puis relancez la génération."
            });

        var bulletinsExistants = await _bulletins.ObtenirTousAsync(request.EtablissementId, ct);

        foreach (var inscription in roster)
        {
            var synthesePeriode = syntheses.SingleOrDefault(s => s.EleveId == inscription.EleveId);
            if (synthesePeriode is null)
                continue;

            var bulletinsPrecedents = bulletinsExistants
                .Where(b => b.InscriptionId == inscription.Id && b.PeriodeId == request.PeriodeId)
                .ToList();
            var version = bulletinsPrecedents.Count == 0 ? 1 : bulletinsPrecedents.Max(b => b.Version) + 1;
            // Générer ne publie jamais (RAPPORT.md §114, F8) : un bulletin se relit avant d'être publié. Une
            // nouvelle version d'un bulletin déjà publié reste « Corrigé », pour que la famille garde l'information.
            var dejaPublie = bulletinsPrecedents.Any(b => b.Statut is StatutBulletin.Publie or StatutBulletin.Corrige);
            var statutInitial = dejaPublie ? StatutBulletin.Corrige : StatutBulletin.Genere;

            var bulletin = new Bulletin(
                request.EtablissementId, inscription.Id, request.PeriodeId, inscription.EleveId, request.ClasseId,
                version, statutInitial, request.GenerePar, gabarit.GabaritId);
            _bulletins.Ajouter(bulletin);

            if (lignesCalculeesParEleve.TryGetValue(inscription.EleveId, out var lignesCalculees))
            {
                foreach (var ligneCalculee in lignesCalculees)
                {
                    var nomMatiere = matieresParId.TryGetValue(ligneCalculee.MatiereId, out var matiere) ? matiere.Nom : "Matière inconnue";
                    var coefficient = coefficientsParMatiere[ligneCalculee.MatiereId];
                    string? nomEnseignant = null;
                    if (affectationsParMatiere.TryGetValue(ligneCalculee.MatiereId, out var affectation)
                        && enseignantsParId.TryGetValue(affectation.EnseignantId, out var enseignant))
                        nomEnseignant = $"{enseignant.Prenom} {enseignant.Nom}";

                    var ligneBulletin = new LigneBulletin(
                        request.EtablissementId, bulletin.Id, ligneCalculee.MatiereId, nomMatiere, coefficient, nomEnseignant,
                        ligneCalculee.MoyenneEleve, ligneCalculee.MoyenneClasse, ligneCalculee.RangMatiere,
                        BulletinCalculateur.CalculerAppreciation(ligneCalculee.MoyenneEleve));
                    _lignesBulletin.Ajouter(ligneBulletin);
                }
            }

            var syntheseBulletin = new SyntheseBulletin(
                request.EtablissementId, bulletin.Id, synthesePeriode.MoyenneGenerale, moyenneClasseGenerale,
                synthesePeriode.Rang, synthesePeriode.EffectifClasse);
            _synthesesBulletin.Ajouter(syntheseBulletin);
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
