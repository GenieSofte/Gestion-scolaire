using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

/// <summary>Unicité de la carte valable d'un élève pour l'année, revalidée au push (RAPPORT.md §127.6-D, lot 2).</summary>
[Collection("PostgreSql")]
public class EfCarteScolaireRepositoryTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 25, 9, 0, 0, DateTimeKind.Utc);
    private readonly PostgreSqlFixture _fixture;

    public EfCarteScolaireRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid eleveId, Guid inscriptionId, Guid anneeId)> CreerPrerequisAsync(string suffixe)
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, $"École de test carte {suffixe}", Secteur.Public);
        var statutEleve = new StatutEleve($"INSCRIT-CARTE-{suffixe}", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, $"CSB-{suffixe}", "Amina", "Souley", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);
        var niveauClasse = new NiveauClasse(etablissement.Id, "6e", Cycle.College);
        var anneeScolaire = new AnneeScolaire(etablissement.Id, "2026-2027", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var classe = new Classe(etablissement.Id, "6e A", niveauClasse.Id, anneeScolaire.Id, Cycle.College, TypeEnseignement.General);
        var inscription = new Inscription(etablissement.Id, eleve.Id, anneeScolaire.Id, classe.Id, TypeInscription.Nouvelle);

        contexte.Etablissements.Add(etablissement);
        contexte.StatutsEleves.Add(statutEleve);
        contexte.Eleves.Add(eleve);
        contexte.Add(niveauClasse);
        contexte.Add(anneeScolaire);
        contexte.Add(classe);
        contexte.Add(inscription);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, eleve.Id, inscription.Id, anneeScolaire.Id);
    }

    [Fact]
    public async Task Une_autre_carte_valable_de_l_eleve_pour_l_annee_est_detectee()
    {
        var (etablissementId, eleveId, inscriptionId, anneeId) = await CreerPrerequisAsync("1");
        var existante = CarteScolaire.Emettre(etablissementId, eleveId, inscriptionId, anneeId, "CSB-1", 2026, 1, null, Maintenant);
        await using (var contexte = _fixture.CreerContexte())
        {
            contexte.CartesScolaires.Add(existante);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfCarteScolaireRepository(contexte);

            Assert.True(await depot.ExisteAutreCarteValableAsync(etablissementId, eleveId, anneeId, Guid.NewGuid(), CancellationToken.None));
            Assert.False(await depot.ExisteAutreCarteValableAsync(etablissementId, eleveId, anneeId, existante.Id, CancellationToken.None));
        }
    }

    /// <summary>RAPPORT.md §231 : le code court se cherche dans l'école seulement ; la carte elle-même ne compte pas.</summary>
    [Fact]
    public async Task Un_code_deja_porte_dans_l_ecole_est_detecte()
    {
        var (etablissementId, eleveId, inscriptionId, anneeId) = await CreerPrerequisAsync("3");
        var (autreEcoleId, autreEleveId, autreInscriptionId, autreAnneeId) = await CreerPrerequisAsync("4");
        var existante = CarteScolaire.Emettre(etablissementId, eleveId, inscriptionId, anneeId, "CSB-3", 2026, 1, null, Maintenant, "K7M2QX9P");
        await using (var contexte = _fixture.CreerContexte())
        {
            contexte.CartesScolaires.Add(existante);
            contexte.CartesScolaires.Add(CarteScolaire.Emettre(autreEcoleId, autreEleveId, autreInscriptionId, autreAnneeId, "CSB-4", 2026, 1, null,
                Maintenant, "P4WX7HKD"));
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfCarteScolaireRepository(contexte);

            Assert.True(await depot.ExisteCodeAsync(etablissementId, "K7M2QX9P", Guid.NewGuid(), CancellationToken.None));
            Assert.False(await depot.ExisteCodeAsync(etablissementId, "K7M2QX9P", existante.Id, CancellationToken.None));
            Assert.False(await depot.ExisteCodeAsync(etablissementId, "P4WX7HKD", Guid.NewGuid(), CancellationToken.None));
        }
    }

    [Fact]
    public async Task Une_carte_remplacee_ne_compte_plus_comme_carte_valable()
    {
        var (etablissementId, eleveId, inscriptionId, anneeId) = await CreerPrerequisAsync("2");
        var remplacee = CarteScolaire.Emettre(etablissementId, eleveId, inscriptionId, anneeId, "CSB-2", 2026, 1, null, Maintenant);
        remplacee.Remplacer("Carte abîmée", Maintenant);
        await using (var contexte = _fixture.CreerContexte())
        {
            contexte.CartesScolaires.Add(remplacee);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfCarteScolaireRepository(contexte);

            Assert.False(await depot.ExisteAutreCarteValableAsync(etablissementId, eleveId, anneeId, Guid.NewGuid(), CancellationToken.None));
        }
    }
}
