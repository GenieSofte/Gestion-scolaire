using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class ChangementServeurTests
{
    [Fact]
    public void Constructeur_cree_un_changement_valide()
    {
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var idChangementClient = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        var changement = new ChangementServeur(etablissementId, "eleve", enregistrementId, "Creation", idChangementClient, maintenant);

        Assert.NotEqual(Guid.Empty, changement.Id);
        Assert.Equal(etablissementId, changement.EtablissementId);
        Assert.Equal("eleve", changement.NomTable);
        Assert.Equal(enregistrementId, changement.EnregistrementId);
        Assert.Equal("Creation", changement.TypeOperation);
        Assert.Equal(idChangementClient, changement.IdChangementClient);
        Assert.Equal(maintenant, changement.DateApplication);
        Assert.Equal(0, changement.NumeroSequence);
    }

    [Fact]
    public void Constructeur_refuse_nom_table_vide()
    {
        Assert.Throws<DomainException>(() =>
            new ChangementServeur(Guid.NewGuid(), "", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_refuse_type_operation_invalide()
    {
        Assert.Throws<DomainException>(() =>
            new ChangementServeur(Guid.NewGuid(), "eleve", Guid.NewGuid(), "TypeInconnu", Guid.NewGuid(), DateTime.UtcNow));
    }
}
