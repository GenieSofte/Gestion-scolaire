using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class FiliereTests
{
    [Fact]
    public void Constructeur_cree_une_filiere_valide()
    {
        var etablissementId = Guid.NewGuid();
        var typeFiliereId = Guid.NewGuid();

        var filiere = new Filiere(etablissementId, "Série C - Terminale", typeFiliereId);

        Assert.NotEqual(Guid.Empty, filiere.Id);
        Assert.Equal(etablissementId, filiere.EtablissementId);
        Assert.Equal("Série C - Terminale", filiere.Nom);
        Assert.Equal(typeFiliereId, filiere.TypeFiliereId);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_vide()
    {
        Assert.Throws<DomainException>(() => new Filiere(Guid.NewGuid(), "", Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_un_type_filiere_vide()
    {
        Assert.Throws<DomainException>(() => new Filiere(Guid.NewGuid(), "Série C", Guid.Empty));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_150_caracteres()
    {
        var nom = new string('a', 150);
        var filiere = new Filiere(Guid.NewGuid(), nom, Guid.NewGuid());
        Assert.Equal(nom, filiere.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_151_caracteres()
    {
        var nom = new string('a', 151);
        Assert.Throws<DomainException>(() => new Filiere(Guid.NewGuid(), nom, Guid.NewGuid()));
    }

    [Fact]
    public void Modifier_met_a_jour_le_nom_sans_toucher_le_type_filiere()
    {
        var typeFiliereId = Guid.NewGuid();
        var filiere = new Filiere(Guid.NewGuid(), "Série C - Terminale", typeFiliereId);
        var maintenant = DateTime.UtcNow;

        filiere.Modifier("Série C - Terminale (révisée)", maintenant);

        Assert.Equal("Série C - Terminale (révisée)", filiere.Nom);
        Assert.Equal(typeFiliereId, filiere.TypeFiliereId);
        Assert.Equal(maintenant, filiere.DateModification);
    }

    [Fact]
    public void Modifier_refuse_un_nom_vide()
    {
        var filiere = new Filiere(Guid.NewGuid(), "Série C", Guid.NewGuid());

        Assert.Throws<DomainException>(() => filiere.Modifier("", DateTime.UtcNow));
    }

    [Fact]
    public void MarquerSupprime_archive_la_filiere()
    {
        var filiere = new Filiere(Guid.NewGuid(), "Série C", Guid.NewGuid());
        var utilisateurId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        filiere.MarquerSupprime(utilisateurId, maintenant);

        Assert.True(filiere.EstSupprime);
        Assert.Equal(maintenant, filiere.SupprimeLe);
        Assert.Equal(utilisateurId, filiere.SupprimeParId);
    }
}
