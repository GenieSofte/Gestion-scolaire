using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceFilieresLocalTests
{
    [Fact]
    public async Task CreerFiliereAsync_leve_une_exception_quand_le_type_de_filiere_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        var service = new ServiceFilieresLocal();
        var requete = new CreerFiliereApiRequest("Filière test", Guid.NewGuid());

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CreerFiliereAsync(requete, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CreerFiliereAsync_leve_une_exception_quand_le_type_de_filiere_appartient_a_un_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var autreEtablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        Guid typeFiliereId;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var typeFiliere = new TypeFiliere("TYPE-X", "Type X", systeme: false, autreEtablissementId);
            typeFiliereId = typeFiliere.Id;
            new LocalTypeFiliereRepository(contexte).Ajouter(typeFiliere);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var service = new ServiceFilieresLocal();
        var requete = new CreerFiliereApiRequest("Filière test", typeFiliereId);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CreerFiliereAsync(requete, TestContext.Current.CancellationToken));
    }
}
