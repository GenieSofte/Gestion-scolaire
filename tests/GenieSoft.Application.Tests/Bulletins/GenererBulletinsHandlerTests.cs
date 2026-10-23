using System.Text.Json;
using GenieSoft.Application.Bulletins.Commands.GenererBulletins;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Bulletins;

public class GenererBulletinsHandlerTests
{
    private readonly Guid _etablissementId = Guid.NewGuid();
    private readonly Guid _classeId = Guid.NewGuid();
    private readonly Guid _periodeId = Guid.NewGuid();
    private readonly Guid _niveauClasseId = Guid.NewGuid();
    private readonly Guid _anneeScolaireId = Guid.NewGuid();
    private readonly Guid _matiereId = Guid.NewGuid();
    private readonly Guid _eleveId = Guid.NewGuid();
    private readonly Guid _inscriptionId = Guid.NewGuid();
    private readonly Mock<INiveauClasseRepository> _niveaux = new();

    /// <summary>Une ligne de gabarit avec son modèle typé (RAPPORT.md §119) : sans définition, <c>ChoixModeleBulletin</c> l'ignore et retombe
    /// sur le modèle intégré. La définition n'a pas de fabrique publique pour un modèle « système » : on la pose par réflexion.</summary>
    private static GabaritBulletin AvecDefinition(GabaritBulletin gabarit)
    {
        typeof(GabaritBulletin).GetProperty(nameof(GabaritBulletin.Definition))!.SetValue(gabarit, ModelesBulletinPrets.CollegeLycee.Serialiser());
        return gabarit;
    }

    private (Mock<IClasseRepository> classes, Mock<IPeriodeNotationRepository> periodes, Mock<IInscriptionRepository> inscriptions,
        Mock<ISynthesePeriodeEleveRepository> synthesesPeriode, Mock<IMatiereRepository> matieres, Mock<IAffectationEnseignantRepository> affectations,
        Mock<IEnseignantRepository> enseignants, Mock<ICoefficientMatiereRepository> coefficients, Mock<IGabaritBulletinRepository> gabarits,
        Mock<IBulletinRepository> bulletins, Mock<ILigneBulletinRepository> lignesBulletin, Mock<ISyntheseBulletinRepository> synthesesBulletin,
        Mock<IUnitOfWork> uow, GenererBulletinsHandler handler, Inscription inscription, GabaritBulletin gabarit, Matiere matiere)
        CreerHandler(bool validationAvantPublication = false, decimal? moyenneGenerale = 14m, Func<Guid, IReadOnlyList<Bulletin>>? bulletinsExistantsFactory = null)
    {
        var classes = new Mock<IClasseRepository>();
        var periodes = new Mock<IPeriodeNotationRepository>();
        var inscriptions = new Mock<IInscriptionRepository>();
        var synthesesPeriode = new Mock<ISynthesePeriodeEleveRepository>();
        var matieres = new Mock<IMatiereRepository>();
        var affectations = new Mock<IAffectationEnseignantRepository>();
        var enseignants = new Mock<IEnseignantRepository>();
        var coefficients = new Mock<ICoefficientMatiereRepository>();
        var gabarits = new Mock<IGabaritBulletinRepository>();
        var bulletins = new Mock<IBulletinRepository>();
        var lignesBulletin = new Mock<ILigneBulletinRepository>();
        var synthesesBulletin = new Mock<ISyntheseBulletinRepository>();
        var uow = new Mock<IUnitOfWork>();

        var classe = new Classe(_etablissementId, "6e A", _niveauClasseId, _anneeScolaireId, Cycle.College, TypeEnseignement.General);
        var periode = new PeriodeNotation(_etablissementId, _anneeScolaireId, "Trimestre 1", DateTime.UtcNow.AddMonths(-3), DateTime.UtcNow.AddMonths(-1));
        var inscription = new Inscription(_etablissementId, _eleveId, _anneeScolaireId, _classeId, TypeInscription.Nouvelle);
        var matiere = new Matiere(_etablissementId, "Mathématiques");
        var moyennesJson = JsonSerializer.Serialize(new Dictionary<Guid, decimal> { [matiere.Id] = 15m });
        var synthesePeriode = new SynthesePeriodeEleve(_etablissementId, _eleveId, _periodeId, _classeId, moyennesJson, moyenneGenerale, 1, 1);
        var gabarit = AvecDefinition(new GabaritBulletin("Gabarit standard", null, null, null, true, true, null, validationAvantPublication));

        classes.Setup(c => c.ObtenirParIdAsync(_classeId, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(classe);
        periodes.Setup(p => p.ObtenirParIdAsync(_periodeId, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(periode);
        inscriptions.Setup(i => i.ObtenirToutesAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Inscription> { inscription });
        synthesesPeriode.Setup(s => s.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SynthesePeriodeEleve> { synthesePeriode });
        matieres.Setup(m => m.ObtenirToutesAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Matiere> { matiere });
        affectations.Setup(a => a.ObtenirToutesAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<AffectationEnseignant>());
        enseignants.Setup(e => e.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Enseignant>());
        coefficients.Setup(c => c.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CoefficientMatiere> { new(_etablissementId, matiere.Id, _niveauClasseId, _anneeScolaireId, 2m) });
        gabarits.Setup(g => g.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<GabaritBulletin> { gabarit });
        bulletins.Setup(b => b.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(bulletinsExistantsFactory?.Invoke(inscription.Id) ?? new List<Bulletin>());

        var handler = new GenererBulletinsHandler(
            classes.Object, periodes.Object, inscriptions.Object, synthesesPeriode.Object, matieres.Object, affectations.Object,
            enseignants.Object, coefficients.Object, gabarits.Object, bulletins.Object, lignesBulletin.Object, synthesesBulletin.Object, uow.Object,
            _niveaux.Object);

        return (classes, periodes, inscriptions, synthesesPeriode, matieres, affectations, enseignants, coefficients, gabarits,
            bulletins, lignesBulletin, synthesesBulletin, uow, handler, inscription, gabarit, matiere);
    }

    [Fact]
    public async Task Handle_genere_un_bulletin_une_ligne_et_une_synthese_pour_chaque_inscrit()
    {
        var (_, _, _, _, _, _, _, _, _, bulletins, lignesBulletin, synthesesBulletin, uow, handler, inscription, gabarit, _) = CreerHandler();
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, Guid.NewGuid());

        await handler.Handle(commande, CancellationToken.None);

        bulletins.Verify(b => b.Ajouter(It.Is<Bulletin>(
            // GabaritBulletinId (Point 2 de l'audit) : le bulletin trace le gabarit effectivement
            // résolu pour sa génération — nécessaire pour que le Client sache quel gabarit
            // appliquer au rendu.
            bu => bu.InscriptionId == inscription.Id && bu.Version == 1 && bu.Statut == StatutBulletin.Genere && bu.GabaritBulletinId == gabarit.Id)), Times.Once);
        lignesBulletin.Verify(l => l.Ajouter(It.Is<LigneBulletin>(
            li => li.NomMatiere == "Mathématiques" && li.MoyenneEleve == 15m && li.Coefficient == 2m && li.Appreciation == "Encouragements")), Times.Once);
        synthesesBulletin.Verify(s => s.Ajouter(It.Is<SyntheseBulletin>(sy => sy.MoyenneGenerale == 14m)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ne_publie_jamais_a_la_generation_meme_sans_validation_exigee_par_le_gabarit()
    {
        // RAPPORT.md §114, F8 : avant, le gabarit par défaut (sans validation) publiait dès la génération.
        var (_, _, _, _, _, _, _, _, _, bulletins, _, _, _, handler, _, _, _) = CreerHandler(validationAvantPublication: false);
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await handler.Handle(commande, CancellationToken.None);

        bulletins.Verify(b => b.Ajouter(It.Is<Bulletin>(bu => bu.Statut == StatutBulletin.Genere)), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_une_matiere_sans_coefficient_pour_le_niveau()
    {
        var (_, _, _, _, _, _, _, coefficients, _, bulletins, _, _, _, handler, _, _, _) = CreerHandler();
        coefficients.Setup(c => c.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<CoefficientMatiere>());
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        var erreur = await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));

        Assert.Contains("« Mathématiques »", erreur.Erreurs.Single());
        bulletins.Verify(b => b.Ajouter(It.IsAny<Bulletin>()), Times.Never);
    }

    [Fact]
    public async Task Handle_statut_Genere_quand_le_gabarit_exige_une_validation()
    {
        var (_, _, _, _, _, _, _, _, _, bulletins, _, _, _, handler, _, _, _) = CreerHandler(validationAvantPublication: true);
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await handler.Handle(commande, CancellationToken.None);

        bulletins.Verify(b => b.Ajouter(It.Is<Bulletin>(bu => bu.Statut == StatutBulletin.Genere)), Times.Once);
    }

    [Fact]
    public async Task Handle_statut_Corrige_et_version_incrementee_si_une_version_anterieure_a_ete_publiee()
    {
        var (_, _, _, _, _, _, _, _, _, bulletins, _, _, _, handler, _, _, _) = CreerHandler(
            bulletinsExistantsFactory: inscriptionId => new List<Bulletin>
            {
                new Bulletin(_etablissementId, inscriptionId, _periodeId, _eleveId, _classeId, 1, StatutBulletin.Publie, null)
            });
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await handler.Handle(commande, CancellationToken.None);

        bulletins.Verify(b => b.Ajouter(It.Is<Bulletin>(bu => bu.Statut == StatutBulletin.Corrige && bu.Version == 2)), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_aucune_synthese_de_periode_nexiste()
    {
        var (_, _, _, synthesesPeriode, _, _, _, _, _, _, _, _, _, handler, _, _, _) = CreerHandler();
        synthesesPeriode.Setup(s => s.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SynthesePeriodeEleve>());
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_utilise_le_modele_integre_si_aucun_modele_n_existe()
    {
        // RAPPORT.md §119 : plus de refus « aucun gabarit par défaut » — le modèle intégré « Collège / lycée » s'applique, sans gabarit tracé.
        var (_, _, _, _, _, _, _, _, gabarits, bulletins, _, _, _, handler, _, _, _) = CreerHandler();
        gabarits.Setup(g => g.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<GabaritBulletin>());
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await handler.Handle(commande, CancellationToken.None);

        bulletins.Verify(b => b.Ajouter(It.Is<Bulletin>(bu => bu.GabaritBulletinId == null)), Times.Once);
    }

    [Fact]
    public async Task Handle_utilise_le_modele_choisi_pour_le_niveau_de_la_classe()
    {
        var (_, _, _, _, _, _, _, _, gabarits, bulletins, _, _, _, handler, _, gabaritParDefaut, _) = CreerHandler();
        var gabaritDuNiveau = AvecDefinition(new GabaritBulletin("Formation professionnelle", null, null, null, false, false, _etablissementId, true));
        gabarits.Setup(g => g.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<GabaritBulletin> { gabaritParDefaut, gabaritDuNiveau });
        var niveau = new NiveauClasse(_etablissementId, "Terminale pro", Cycle.College);
        niveau.AffecterModeleBulletin(gabaritDuNiveau.Famille, DateTime.UtcNow);
        _niveaux.Setup(n => n.ObtenirParIdAsync(_niveauClasseId, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(niveau);
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await handler.Handle(commande, CancellationToken.None);

        bulletins.Verify(b => b.Ajouter(It.Is<Bulletin>(bu => bu.GabaritBulletinId == gabaritDuNiveau.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_prefere_le_gabarit_etablissement_au_gabarit_systeme()
    {
        // Le statut ne dépend plus du gabarit (§114, F8) : c'est GabaritBulletinId qui dit lequel a été retenu.
        var (_, _, _, _, _, _, _, _, gabarits, bulletins, _, _, _, handler, _, gabaritSysteme, _) = CreerHandler(validationAvantPublication: false);
        var gabaritEtablissement = AvecDefinition(new GabaritBulletin("Gabarit établissement", null, null, null, true, false, _etablissementId, true));
        gabarits.Setup(g => g.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<GabaritBulletin> { gabaritSysteme, gabaritEtablissement });
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await handler.Handle(commande, CancellationToken.None);

        bulletins.Verify(b => b.Ajouter(It.Is<Bulletin>(bu => bu.GabaritBulletinId == gabaritEtablissement.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_classe_introuvable()
    {
        var (classes, _, _, _, _, _, _, _, _, _, _, _, _, handler, _, _, _) = CreerHandler();
        classes.Setup(c => c.ObtenirParIdAsync(_classeId, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Classe?)null);
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ne_leve_pas_si_deux_affectations_partagent_la_meme_matiere()
    {
        // Régression : aucune contrainte unique n'empêche deux AffectationEnseignant pour la même
        // (Classe, Matière, AnnéeScolaire) — un .ToDictionary(a => a.MatiereId) planterait ici.
        var (_, _, _, _, _, affectations, enseignants, _, _, bulletins, lignesBulletin, _, _, handler, _, _, matiere) = CreerHandler();
        var statutEnseignantId = Guid.NewGuid();
        var enseignant1 = new Enseignant(_etablissementId, "Amadou", "Ibrahim", statutEnseignantId);
        var enseignant2 = new Enseignant(_etablissementId, "Halima", "Moussa", statutEnseignantId);
        var affectation1 = new AffectationEnseignant(_etablissementId, enseignant1.Id, _classeId, matiere.Id, _anneeScolaireId);
        var affectation2 = new AffectationEnseignant(_etablissementId, enseignant2.Id, _classeId, matiere.Id, _anneeScolaireId);
        affectations.Setup(a => a.ObtenirToutesAsync(_etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AffectationEnseignant> { affectation1, affectation2 });
        enseignants.Setup(e => e.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Enseignant> { enseignant1, enseignant2 });
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await handler.Handle(commande, CancellationToken.None);

        bulletins.Verify(b => b.Ajouter(It.IsAny<Bulletin>()), Times.Once);
        lignesBulletin.Verify(l => l.Ajouter(It.Is<LigneBulletin>(li => li.NomEnseignant == "Amadou Ibrahim" || li.NomEnseignant == "Halima Moussa")), Times.Once);
    }

    [Fact]
    public async Task Handle_genere_un_seul_bulletin_si_leleve_a_deux_inscriptions_pour_la_meme_classe()
    {
        // Régression : aucune contrainte unique n'empêche deux Inscription pour le même (Élève, Classe) —
        // sans dédoublonnage par EleveId, le roster produirait deux bulletins pour ce même élève.
        var (_, _, inscriptions, _, _, _, _, _, _, bulletins, _, synthesesBulletin, _, handler, inscription, _, _) = CreerHandler();
        var inscriptionDupliquee = new Inscription(_etablissementId, _eleveId, _anneeScolaireId, _classeId, TypeInscription.Nouvelle);
        inscriptions.Setup(i => i.ObtenirToutesAsync(_etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Inscription> { inscription, inscriptionDupliquee });
        var commande = new GenererBulletinsCommand(_etablissementId, _classeId, _periodeId, null);

        await handler.Handle(commande, CancellationToken.None);

        bulletins.Verify(b => b.Ajouter(It.IsAny<Bulletin>()), Times.Once);
        synthesesBulletin.Verify(s => s.Ajouter(It.IsAny<SyntheseBulletin>()), Times.Once);
    }
}
