using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class JournalAuditTests
{
    [Fact]
    public void Constructeur_cree_une_entree_daudit_valide()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var horodatage = new DateTime(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

        var entree = new JournalAudit(etablissementId, utilisateurId, "connexion", horodatage,
            module: "utilisateur", typeEntite: "Utilisateur");

        Assert.NotEqual(Guid.Empty, entree.Id);
        Assert.Equal(utilisateurId, entree.UtilisateurId);
        Assert.Equal("connexion", entree.Action);
        Assert.Equal("utilisateur", entree.Module);
        Assert.Equal("Utilisateur", entree.TypeEntite);
        Assert.Equal(horodatage, entree.Horodatage);
    }

    [Fact]
    public void Constructeur_refuse_utilisateur_vide()
    {
        Assert.Throws<DomainException>(() => new JournalAudit(Guid.NewGuid(), Guid.Empty, "connexion", DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_refuse_action_vide()
    {
        Assert.Throws<DomainException>(() => new JournalAudit(Guid.NewGuid(), Guid.NewGuid(), "", DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_accepte_une_action_de_exactement_100_caracteres()
    {
        var action = new string('a', 100);
        var entree = new JournalAudit(Guid.NewGuid(), Guid.NewGuid(), action, DateTime.UtcNow);
        Assert.Equal(action, entree.Action);
    }

    [Fact]
    public void Constructeur_refuse_une_action_de_101_caracteres()
    {
        var action = new string('a', 101);
        Assert.Throws<DomainException>(() => new JournalAudit(Guid.NewGuid(), Guid.NewGuid(), action, DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_accepte_un_module_de_exactement_50_caracteres()
    {
        var module = new string('a', 50);
        var entree = new JournalAudit(Guid.NewGuid(), Guid.NewGuid(), "connexion", DateTime.UtcNow, module: module);
        Assert.Equal(module, entree.Module);
    }

    [Fact]
    public void Constructeur_refuse_un_module_de_51_caracteres()
    {
        var module = new string('a', 51);
        Assert.Throws<DomainException>(() => new JournalAudit(Guid.NewGuid(), Guid.NewGuid(), "connexion", DateTime.UtcNow, module: module));
    }

    [Fact]
    public void Constructeur_accepte_un_type_entite_de_exactement_50_caracteres()
    {
        var typeEntite = new string('a', 50);
        var entree = new JournalAudit(Guid.NewGuid(), Guid.NewGuid(), "connexion", DateTime.UtcNow, typeEntite: typeEntite);
        Assert.Equal(typeEntite, entree.TypeEntite);
    }

    [Fact]
    public void Constructeur_refuse_un_type_entite_de_51_caracteres()
    {
        var typeEntite = new string('a', 51);
        Assert.Throws<DomainException>(() => new JournalAudit(Guid.NewGuid(), Guid.NewGuid(), "connexion", DateTime.UtcNow, typeEntite: typeEntite));
    }
}
