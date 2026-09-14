using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class RoleTests
{
    [Fact]
    public void Role_systeme_ne_peut_pas_avoir_un_etablissement()
    {
        Assert.Throws<DomainException>(() =>
            new Role("ADMINISTRATEUR", "Administrateur", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Role_personnalise_doit_avoir_un_etablissement()
    {
        Assert.Throws<DomainException>(() =>
            new Role("COORDINATEUR", "Coordinateur pédagogique", systeme: false, etablissementId: null));
    }

    [Fact]
    public void Role_systeme_sans_etablissement_est_valide()
    {
        var role = new Role("ADMINISTRATEUR", "Administrateur", systeme: true, etablissementId: null);

        Assert.True(role.Systeme);
        Assert.Null(role.EtablissementId);
    }

    [Fact]
    public void Role_personnalise_avec_etablissement_est_valide()
    {
        var etablissementId = Guid.NewGuid();
        var role = new Role("COORDINATEUR", "Coordinateur pédagogique", systeme: false, etablissementId: etablissementId);

        Assert.False(role.Systeme);
        Assert.Equal(etablissementId, role.EtablissementId);
    }

    [Fact]
    public void Permission_Code_combine_module_et_action()
    {
        var permission = new Permission("utilisateur", "consulter");

        Assert.Equal("utilisateur.consulter", permission.Code);
    }
}
