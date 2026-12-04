using GenieSoft.Application.Enseignants.Queries.ObtenirDocumentsEnseignant;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Enseignants;

/// <summary>Audit S6 : un document rangé dans le dossier du serveur garde sa vraie taille dans la liste (elle affichait 0 o).</summary>
public class ObtenirDocumentsEnseignantTailleTests
{
    [Fact]
    public async Task La_taille_reste_juste_quand_le_fichier_est_dans_le_dossier()
    {
        var etablissement = Guid.NewGuid();
        var enseignant = Guid.NewGuid();
        var contenu = "%PDF-1.7 contenu de test"u8.ToArray();
        var document = new DocumentEnseignant(etablissement, enseignant, "Diplôme", "diplome.pdf", contenu);
        document.ConfierAuStockage($"{etablissement:N}/{new string('a', 64)}.bin"); // contenu retiré de la base

        var depot = new Mock<IDocumentEnseignantRepository>();
        depot.Setup(d => d.ObtenirParEnseignantAsync(enseignant, etablissement, It.IsAny<CancellationToken>())).ReturnsAsync([document]);

        var liste = await new ObtenirDocumentsEnseignantHandler(depot.Object)
            .Handle(new ObtenirDocumentsEnseignantQuery(etablissement, enseignant), CancellationToken.None);

        Assert.Equal(contenu.Length, Assert.Single(liste).TailleOctets);
    }
}
