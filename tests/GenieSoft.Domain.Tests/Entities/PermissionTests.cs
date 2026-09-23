using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class PermissionTests
{
    [Fact]
    public void Constructeur_cree_une_permission_valide()
    {
        var permission = new Permission("utilisateur", "consulter", "propre");

        Assert.NotEqual(Guid.Empty, permission.Id);
        Assert.Equal("utilisateur", permission.Module);
        Assert.Equal("consulter", permission.Action);
        Assert.Equal("propre", permission.Portee);
        Assert.Equal("utilisateur.consulter", permission.Code);
    }

    [Fact]
    public void Constructeur_refuse_module_vide()
    {
        Assert.Throws<DomainException>(() => new Permission("", "consulter"));
    }

    [Fact]
    public void Constructeur_refuse_action_vide()
    {
        Assert.Throws<DomainException>(() => new Permission("utilisateur", ""));
    }

    [Fact]
    public void Constructeur_accepte_un_module_de_exactement_50_caracteres()
    {
        var module = new string('a', 50);
        var permission = new Permission(module, "consulter");
        Assert.Equal(module, permission.Module);
    }

    [Fact]
    public void Constructeur_refuse_un_module_de_51_caracteres()
    {
        var module = new string('a', 51);
        Assert.Throws<DomainException>(() => new Permission(module, "consulter"));
    }

    [Fact]
    public void Constructeur_accepte_une_action_de_exactement_50_caracteres()
    {
        var action = new string('a', 50);
        var permission = new Permission("utilisateur", action);
        Assert.Equal(action, permission.Action);
    }

    [Fact]
    public void Constructeur_refuse_une_action_de_51_caracteres()
    {
        var action = new string('a', 51);
        Assert.Throws<DomainException>(() => new Permission("utilisateur", action));
    }

    [Fact]
    public void Constructeur_accepte_une_portee_de_exactement_50_caracteres()
    {
        var portee = new string('a', 50);
        var permission = new Permission("utilisateur", "consulter", portee);
        Assert.Equal(portee, permission.Portee);
    }

    [Fact]
    public void Constructeur_refuse_une_portee_de_51_caracteres()
    {
        var portee = new string('a', 51);
        Assert.Throws<DomainException>(() => new Permission("utilisateur", "consulter", portee));
    }
}
