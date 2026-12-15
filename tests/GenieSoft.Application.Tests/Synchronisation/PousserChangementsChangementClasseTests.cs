using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>RAPPORT.md §223 : une inscription poussée en modification ne fait que changer de classe, sous le droit inscription.changer_classe,
/// vers une classe de la même année qui n'est pas archivée.</summary>
public class PousserChangementsChangementClasseTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();
    private static readonly Guid AnneeId = Guid.NewGuid();

    /// <summary>4e B compte déjà un élève actif. <paramref name="capaciteCible"/> : sa capacité (aucune par défaut).
    /// <paramref name="anneeCloturee"/> : l'année de l'inscription est finie et une autre est en cours.</summary>
    private static async Task<ResultatChangementDto> Pousser(Dictionary<string, object?> champs, string[] permissions, bool cibleArchivee = false,
        int? capaciteCible = null, bool anneeCloturee = false)
    {
        var avant = new Classe(EtablissementId, "4e A", Guid.NewGuid(), AnneeId, Cycle.College, TypeEnseignement.General);
        var cible = new Classe(EtablissementId, "4e B", avant.NiveauClasseId, AnneeId, Cycle.College, TypeEnseignement.General, capacite: capaciteCible);
        if (cibleArchivee) cible.MarquerSupprime(null, DateTime.UtcNow);
        var awa = new Eleve(Guid.NewGuid(), EtablissementId, "M-0154", "Awa", "DIALLO", DateTime.UtcNow.AddYears(-13), Guid.NewGuid());
        var inscription = new Inscription(EtablissementId, awa.Id, AnneeId, avant.Id, TypeInscription.Nouvelle);
        var occupant = new Eleve(Guid.NewGuid(), EtablissementId, "M-0153", "Moussa", "TRAORÉ", DateTime.UtcNow.AddYears(-13), Guid.NewGuid());
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("inscription", inscription.Id, It.IsAny<CancellationToken>())).ReturnsAsync(inscription);
        registre.Setup(r => r.ObtenirParIdAsync("eleve", awa.Id, It.IsAny<CancellationToken>())).ReturnsAsync(awa);
        registre.Setup(r => r.ObtenirParIdAsync("classe", avant.Id, It.IsAny<CancellationToken>())).ReturnsAsync(avant);
        registre.Setup(r => r.ObtenirParIdAsync("classe", cible.Id, It.IsAny<CancellationToken>())).ReturnsAsync(cible);
        var inscriptions = new Mock<IInscriptionRepository>();
        inscriptions.Setup(r => r.ObtenirToutesAsync(EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Inscription> { inscription, new(EtablissementId, occupant.Id, AnneeId, cible.Id, TypeInscription.Nouvelle) });
        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(r => r.ObtenirTousAsync(EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Eleve> { occupant });
        var annees = new Mock<IAnneeScolaireRepository>();
        if (anneeCloturee)
        {
            var debut = DateTime.UtcNow.Date.AddMonths(-15);
            var finie = new AnneeScolaire(EtablissementId, $"{debut.Year}-{debut.Year + 1}", debut, debut.AddMonths(10), id: AnneeId);
            var enCours = new AnneeScolaire(EtablissementId, $"{debut.Year + 1}-{debut.Year + 2}", debut.AddMonths(12), debut.AddMonths(22));
            registre.Setup(r => r.ObtenirParIdAsync("anneescolaire", AnneeId, It.IsAny<CancellationToken>())).ReturnsAsync(finie);
            annees.Setup(r => r.ObtenirToutesAsync(EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<AnneeScolaire> { finie, enCours });
        }
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            inscriptions: inscriptions.Object, eleves: eleves.Object, anneesScolaires: anneeCloturee ? annees.Object : null);

        champs.TryAdd(nameof(Inscription.ClasseId), cible.Id);
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "inscription", inscription.Id, "Modification",
            champs.ToDictionary(c => c.Key, c => JsonSerializer.SerializeToElement(c.Value)),
            champs.ToDictionary(c => c.Key, _ => DateTime.UtcNow.AddMinutes(1)));
        return Assert.Single(await handler.Handle(
            new PousserChangementsCommand(EtablissementId, Guid.NewGuid(), [changement], Permissions: permissions, VersionProtocole: 2), CancellationToken.None));
    }

    [Fact]
    public async Task Changer_de_classe_dans_la_meme_annee_est_accepte_avec_le_droit()
    {
        var resultat = await Pousser([], ["inscription.changer_classe"]);

        Assert.NotEqual("Rejete", resultat.Statut);
    }

    [Fact]
    public async Task Sans_le_droit_le_changement_de_classe_est_refuse()
    {
        var resultat = await Pousser([], ["inscription.creer"]);

        Assert.Equal("Rejete", resultat.Statut);
    }

    [Fact]
    public async Task Une_classe_archivee_est_refusee_avec_un_message_clair()
    {
        var resultat = await Pousser([], ["inscription.changer_classe"], cibleArchivee: true);

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Equal("Awa DIALLO : la classe 4e B est archivée. Le changement de classe n'a pas été envoyé : ouvrez sa fiche et choisissez une autre classe.",
            resultat.Motif);
    }

    [Fact]
    public async Task Une_inscription_ne_change_pas_d_annee_ni_d_eleve()
    {
        var resultat = await Pousser(new() { [nameof(Inscription.AnneeScolaireId)] = Guid.NewGuid() }, ["inscription.changer_classe"]);

        Assert.Equal("Rejete", resultat.Statut);
    }

    /// <summary>RAPPORT.md §224 : un autre poste a rempli 4e B pendant que celui-ci était hors ligne. Avec une place libre, le changement passe.</summary>
    [Fact]
    public async Task Une_classe_remplie_entre_temps_est_refusee_au_serveur()
    {
        var complete = await Pousser([], ["inscription.changer_classe"], capaciteCible: 1);
        var unePlace = await Pousser([], ["inscription.changer_classe"], capaciteCible: 2);

        Assert.Equal("Rejete", complete.Statut);
        Assert.Equal("Awa DIALLO : la classe 4e B est complète (1 / 1). Le changement de classe n'a pas été envoyé : ouvrez sa fiche et choisissez une autre classe.",
            complete.Motif);
        Assert.NotEqual("Rejete", unePlace.Statut);
    }

    /// <summary>RAPPORT.md §224 : le poste a changé l'élève de classe le dernier jour de l'année et ne synchronise qu'après : l'année est
    /// clôturée, le serveur refuse.</summary>
    [Fact]
    public async Task Un_changement_de_classe_dans_une_annee_cloturee_est_refuse()
    {
        var resultat = await Pousser([], ["inscription.changer_classe"], anneeCloturee: true);

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Equal(AnneeScolaire.MessageAnneeCloturee, resultat.Motif);
    }
}
