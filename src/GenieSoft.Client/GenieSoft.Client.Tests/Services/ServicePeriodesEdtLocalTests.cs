using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Périodes d'emploi du temps sur le poste : création, recherche par date, duplication vers la semaine suivante. Base SQLite réelle.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServicePeriodesEdtLocalTests : IDisposable
{
    public ServicePeriodesEdtLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly DateTime Lundi = new(2026, 11, 9);

    private static async Task<Guid> PreparerAsync()
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Utilisateur Test");
        contexte.Utilisateurs.Add(utilisateur);
        var annee = new AnneeScolaire(etablissement.Id, "2026-2027", new DateTime(2026, 10, 1), new DateTime(2027, 6, 30));
        contexte.AnneesScolaires.Add(annee);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Utilisateur Test",
            [CodesPermission.CreneauEdtCreer, CodesPermission.CreneauEdtModifier, CodesPermission.CreneauEdtArchiver]);
        return annee.Id;
    }

    [Fact]
    public async Task Dupliquer_copie_la_semaine_et_ses_creneaux_sur_la_semaine_suivante()
    {
        var annee = await PreparerAsync();
        var periodes = new ServicePeriodesEdtLocal();
        var creneaux = new ServiceCreneauxEdtLocal();
        var classe = Guid.NewGuid();
        var semaine1 = await periodes.CreerPeriodeAsync(classe, annee, Lundi, Lundi.AddDays(4), "Semaine 1", Ct);
        await creneaux.CreerCreneauAsync(new CreerCreneauApiRequest(classe, Guid.NewGuid(), Guid.NewGuid(), annee, 1,
            TimeSpan.FromHours(8), TimeSpan.FromHours(10), "A1", semaine1), Ct);

        var semaine2 = await periodes.DupliquerVersPeriodeSuivanteAsync(semaine1, Ct);

        var copie = Assert.Single(await periodes.ObtenirPeriodesAsync(classe, Ct), p => p.Id == semaine2);
        Assert.Equal(Lundi.AddDays(7), copie.DateDebut.Date);
        Assert.Equal(Lundi.AddDays(11), copie.DateFin.Date);
        Assert.Equal(semaine2, (await periodes.TrouverPeriodeAsync(classe, Lundi.AddDays(9), Ct))?.Id);
        var tous = await creneaux.ObtenirCreneauxAsync(classe, null, Ct);
        Assert.Equal(2, tous.Count);
        Assert.Single(tous, c => c.PeriodeEdtId == semaine2 && c.Salle == "A1");
    }

    [Fact]
    public async Task Dupliquer_refuse_si_la_semaine_suivante_existe_deja()
    {
        var annee = await PreparerAsync();
        var periodes = new ServicePeriodesEdtLocal();
        var classe = Guid.NewGuid();
        var semaine1 = await periodes.CreerPeriodeAsync(classe, annee, Lundi, Lundi.AddDays(4), "Semaine 1", Ct);
        await periodes.CreerPeriodeAsync(classe, annee, Lundi.AddDays(7), Lundi.AddDays(11), "Semaine 2", Ct);

        var ex = await Assert.ThrowsAsync<DomainException>(() => periodes.DupliquerVersPeriodeSuivanteAsync(semaine1, Ct));

        Assert.Contains("Semaine 2", ex.Message);
        Assert.Equal(2, (await periodes.ObtenirPeriodesAsync(classe, Ct)).Count);
    }

    [Fact]
    public async Task Archiver_retire_la_periode_et_ses_creneaux()
    {
        var annee = await PreparerAsync();
        var periodes = new ServicePeriodesEdtLocal();
        var creneaux = new ServiceCreneauxEdtLocal();
        var classe = Guid.NewGuid();
        var periode = await periodes.CreerPeriodeAsync(classe, annee, Lundi, Lundi.AddDays(4), null, Ct);
        await creneaux.CreerCreneauAsync(new CreerCreneauApiRequest(classe, Guid.NewGuid(), Guid.NewGuid(), annee, 1,
            TimeSpan.FromHours(8), TimeSpan.FromHours(9), null, periode), Ct);

        await periodes.ArchiverPeriodeAsync(periode, Ct);

        Assert.Empty(await periodes.ObtenirPeriodesAsync(classe, Ct));
        Assert.Empty(await creneaux.ObtenirCreneauxAsync(classe, null, Ct));
    }

    /// <summary>Créneau créé sans période dans une classe qui n'en a aucune : rattaché à la période « Année entière » (Id déterministe),
    /// créée une fois puis réutilisée.</summary>
    [Fact]
    public async Task Creneau_sans_periode_rattache_a_l_annee_entiere()
    {
        var annee = await PreparerAsync();
        var periodes = new ServicePeriodesEdtLocal();
        var creneaux = new ServiceCreneauxEdtLocal();
        var classe = Guid.NewGuid();
        foreach (var jour in new[] { 1, 2 })
            await creneaux.CreerCreneauAsync(new CreerCreneauApiRequest(classe, Guid.NewGuid(), Guid.NewGuid(), annee, jour,
                TimeSpan.FromHours(8), TimeSpan.FromHours(9), null), Ct);

        var periode = Assert.Single(await periodes.ObtenirPeriodesAsync(classe, Ct));
        Assert.Equal(PeriodeEdt.IdAnneeEntiere(classe, annee), periode.Id);
        Assert.Equal(PeriodeEdt.LibelleAnneeEntiere, periode.Libelle);
        Assert.All(await creneaux.ObtenirCreneauxAsync(classe, null, Ct), c => Assert.Equal(periode.Id, c.PeriodeEdtId));
    }
}
