using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Point 8.1 de l'audit (PLAN/RECOMMANDATIONS.md) : ServiceCreneauxEdtLocal est le seul
/// chemin réellement exécuté par l'application — il n'appelait jamais le validateur de l'Api, donc
/// rien n'empêchait deux cours au même moment pour la même classe, le même enseignant ou la même
/// salle. Le refus vient maintenant du service, avec un message qui nomme la ressource, le jour et
/// la plage ; c'est aussi le garde-fou de la duplication d'un jour. Base SQLite réelle, sans mocks.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceCreneauxEdtLocalConflitsTests : IDisposable
{
    public ServiceCreneauxEdtLocalConflitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static async Task PreparerAsync()
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Utilisateur Test");
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Utilisateur Test", [CodesPermission.CreneauEdtCreer, CodesPermission.CreneauEdtModifier]);
    }

    private static CreerCreneauApiRequest Creation(
        Guid classe, Guid enseignant, Guid annee, int jour, int debutHeure, int finHeure, string? salle = null) =>
        new(classe, Guid.NewGuid(), enseignant, annee, jour, TimeSpan.FromHours(debutHeure), TimeSpan.FromHours(finHeure), salle);

    [Fact]
    public async Task Creer_refuse_un_deuxieme_cours_pour_la_meme_classe_au_meme_moment()
    {
        await PreparerAsync();
        var service = new ServiceCreneauxEdtLocal();
        var classe = Guid.NewGuid();
        var annee = Guid.NewGuid();
        await service.CreerCreneauAsync(Creation(classe, Guid.NewGuid(), annee, jour: 1, debutHeure: 8, finHeure: 9), Ct);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            service.CreerCreneauAsync(Creation(classe, Guid.NewGuid(), annee, jour: 1, debutHeure: 8, finHeure: 10), Ct));

        Assert.Equal("Cette classe a déjà un cours lundi de 8h00 à 9h00.", ex.Message);
        Assert.Single(await service.ObtenirCreneauxAsync(null, null, Ct));
    }

    [Fact]
    public async Task Creer_refuse_un_enseignant_deja_pris()
    {
        await PreparerAsync();
        var service = new ServiceCreneauxEdtLocal();
        var enseignant = Guid.NewGuid();
        var annee = Guid.NewGuid();
        await service.CreerCreneauAsync(Creation(Guid.NewGuid(), enseignant, annee, jour: 4, debutHeure: 14, finHeure: 16), Ct);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            service.CreerCreneauAsync(Creation(Guid.NewGuid(), enseignant, annee, jour: 4, debutHeure: 15, finHeure: 17), Ct));

        Assert.Equal("Cet enseignant a déjà un cours jeudi de 14h00 à 16h00.", ex.Message);
    }

    [Fact]
    public async Task Creer_refuse_une_salle_deja_occupee()
    {
        await PreparerAsync();
        var service = new ServiceCreneauxEdtLocal();
        var annee = Guid.NewGuid();
        await service.CreerCreneauAsync(Creation(Guid.NewGuid(), Guid.NewGuid(), annee, jour: 2, debutHeure: 10, finHeure: 11, salle: "B12"), Ct);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            service.CreerCreneauAsync(Creation(Guid.NewGuid(), Guid.NewGuid(), annee, jour: 2, debutHeure: 10, finHeure: 11, salle: "b12"), Ct));

        Assert.Equal("La salle « b12 » est déjà occupée mardi de 10h00 à 11h00.", ex.Message);
    }

    [Fact]
    public async Task Creer_accepte_des_cours_qui_se_suivent_ou_qui_sont_dans_une_autre_annee()
    {
        await PreparerAsync();
        var service = new ServiceCreneauxEdtLocal();
        var classe = Guid.NewGuid();
        var enseignant = Guid.NewGuid();
        var annee = Guid.NewGuid();
        await service.CreerCreneauAsync(Creation(classe, enseignant, annee, jour: 1, debutHeure: 8, finHeure: 9, salle: "B12"), Ct);

        await service.CreerCreneauAsync(Creation(classe, enseignant, annee, jour: 1, debutHeure: 9, finHeure: 10, salle: "B12"), Ct);
        await service.CreerCreneauAsync(Creation(classe, enseignant, Guid.NewGuid(), jour: 1, debutHeure: 8, finHeure: 9, salle: "B12"), Ct);

        Assert.Equal(3, (await service.ObtenirCreneauxAsync(null, null, Ct)).Count);
    }

    [Fact]
    public async Task Modifier_refuse_de_deplacer_un_cours_sur_un_moment_deja_pris_mais_laisse_modifier_le_reste()
    {
        await PreparerAsync();
        var service = new ServiceCreneauxEdtLocal();
        var classe = Guid.NewGuid();
        var enseignant = Guid.NewGuid();
        var annee = Guid.NewGuid();
        await service.CreerCreneauAsync(Creation(classe, Guid.NewGuid(), annee, jour: 1, debutHeure: 10, finHeure: 11), Ct);
        var id = await service.CreerCreneauAsync(Creation(classe, enseignant, annee, jour: 1, debutHeure: 8, finHeure: 9), Ct);
        var matiere = Guid.NewGuid();

        // Déplacé sur le cours de 10h de la même classe : refusé, rien n'est enregistré.
        var ex = await Assert.ThrowsAsync<DomainException>(() => service.ModifierCreneauAsync(id,
            new ModifierCreneauApiRequest(matiere, enseignant, 1, TimeSpan.FromHours(10), TimeSpan.FromHours(11), null), Ct));
        Assert.Equal("Cette classe a déjà un cours lundi de 10h00 à 11h00.", ex.Message);
        Assert.Equal(TimeSpan.FromHours(8), (await service.ObtenirCreneauxAsync(null, null, Ct)).Single(c => c.Id == id).HeureDebut);

        // Changer seulement la salle du même horaire : le cours ne se gêne pas lui-même.
        await service.ModifierCreneauAsync(id,
            new ModifierCreneauApiRequest(matiere, enseignant, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "C3"), Ct);
        Assert.Equal("C3", (await service.ObtenirCreneauxAsync(null, null, Ct)).Single(c => c.Id == id).Salle);
    }
}
