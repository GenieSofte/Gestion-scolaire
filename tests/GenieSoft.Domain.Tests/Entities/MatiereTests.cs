using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class MatiereTests
{
    [Fact]
    public void Constructeur_cree_une_matiere_valide()
    {
        var etablissementId = Guid.NewGuid();

        var matiere = new Matiere(etablissementId, "Mathématiques", "MATH");

        Assert.NotEqual(Guid.Empty, matiere.Id);
        Assert.Equal(etablissementId, matiere.EtablissementId);
        Assert.Equal("Mathématiques", matiere.Nom);
        Assert.Equal("MATH", matiere.Code);
    }

    [Fact]
    public void Constructeur_accepte_un_code_absent()
    {
        var matiere = new Matiere(Guid.NewGuid(), "Éducation civique");

        Assert.Null(matiere.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_vide()
    {
        Assert.Throws<DomainException>(() => new Matiere(Guid.NewGuid(), ""));
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_plus_de_100_caracteres()
    {
        var nomTropLong = new string('A', 101);

        Assert.Throws<DomainException>(() => new Matiere(Guid.NewGuid(), nomTropLong));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_100_caracteres()
    {
        var nomLimite = new string('A', 100);

        var matiere = new Matiere(Guid.NewGuid(), nomLimite);

        Assert.Equal(nomLimite, matiere.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_code_de_plus_de_30_caracteres()
    {
        var codeTropLong = new string('A', 31);

        Assert.Throws<DomainException>(() => new Matiere(Guid.NewGuid(), "Mathématiques", codeTropLong));
    }
}
