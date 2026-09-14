using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfDocumentGenereRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfDocumentGenereRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid eleveId)> CreerPrerequisAsync(string suffixe)
    {
        await using var contexte = _fixture.CreerContexte();

        var etablissement = new Etablissement(PaysConfiguration.IdNiger, $"École de test document {suffixe}", Secteur.Public);
        contexte.Etablissements.Add(etablissement);

        var statutEleve = new StatutEleve($"INSCRIT-{suffixe}", "Inscrit", systeme: true, etablissementId: null);
        contexte.StatutsEleves.Add(statutEleve);

        var eleve = new Eleve(etablissement.Id, $"MAT-{suffixe}", "Amina", "Souley", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);
        contexte.Eleves.Add(eleve);

        await contexte.SaveChangesAsync();
        return (etablissement.Id, eleve.Id);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retrouve_le_document_dans_le_meme_etablissement()
    {
        var (etablissementId, eleveId) = await CreerPrerequisAsync("1");

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfDocumentGenereRepository(contexte);
            depot.Ajouter(new DocumentGenere(etablissementId, eleveId, "certificat_scolarite"));
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfDocumentGenereRepository(contexte);
            var documents = await depot.ObtenirTousAsync(etablissementId, CancellationToken.None);

            var document = Assert.Single(documents);
            Assert.Equal("certificat_scolarite", document.TypeDocument);

            var trouve = await depot.ObtenirParIdAsync(document.Id, etablissementId, CancellationToken.None);
            Assert.NotNull(trouve);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_pour_un_autre_etablissement()
    {
        var (etablissementId, eleveId) = await CreerPrerequisAsync("2");
        var (autreEtablissementId, _) = await CreerPrerequisAsync("3");

        Guid documentId;
        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfDocumentGenereRepository(contexte);
            var document = new DocumentGenere(etablissementId, eleveId, "attestation_reussite");
            depot.Ajouter(document);
            await contexte.SaveChangesAsync();
            documentId = document.Id;
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfDocumentGenereRepository(contexte);
            var trouve = await depot.ObtenirParIdAsync(documentId, autreEtablissementId, CancellationToken.None);
            Assert.Null(trouve);
        }
    }
}
