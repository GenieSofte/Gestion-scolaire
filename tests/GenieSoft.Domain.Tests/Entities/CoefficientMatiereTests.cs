using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class CoefficientMatiereTests
{
    [Fact]
    public void Constructeur_cree_un_coefficient_matiere_valide()
    {
        var etablissementId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();

        var coefficient = new CoefficientMatiere(etablissementId, matiereId, niveauClasseId, anneeScolaireId, 3);

        Assert.NotEqual(Guid.Empty, coefficient.Id);
        Assert.Equal(matiereId, coefficient.MatiereId);
        Assert.Equal(niveauClasseId, coefficient.NiveauClasseId);
        Assert.Equal(anneeScolaireId, coefficient.AnneeScolaireId);
        Assert.Equal(3, coefficient.Coefficient);
    }

    [Fact]
    public void Constructeur_refuse_un_identifiant_obligatoire_vide()
    {
        var etablissementId = Guid.NewGuid();
        var valide = Guid.NewGuid();

        Assert.Throws<DomainException>(() => new CoefficientMatiere(etablissementId, Guid.Empty, valide, valide, 3));
        Assert.Throws<DomainException>(() => new CoefficientMatiere(etablissementId, valide, Guid.Empty, valide, 3));
        Assert.Throws<DomainException>(() => new CoefficientMatiere(etablissementId, valide, valide, Guid.Empty, 3));
    }

    [Fact]
    public void Constructeur_refuse_un_coefficient_negatif_ou_nul()
    {
        var valide = Guid.NewGuid();
        Assert.Throws<DomainException>(() => new CoefficientMatiere(Guid.NewGuid(), valide, valide, valide, 0));
        Assert.Throws<DomainException>(() => new CoefficientMatiere(Guid.NewGuid(), valide, valide, valide, -1));
    }

    [Fact]
    public void Constructeur_accepte_un_coefficient_de_exactement_999_99()
    {
        var valide = Guid.NewGuid();
        var coefficient = new CoefficientMatiere(Guid.NewGuid(), valide, valide, valide, 999.99m);
        Assert.Equal(999.99m, coefficient.Coefficient);
    }

    [Fact]
    public void Constructeur_refuse_un_coefficient_de_1000()
    {
        var valide = Guid.NewGuid();
        Assert.Throws<DomainException>(() => new CoefficientMatiere(Guid.NewGuid(), valide, valide, valide, 1000m));
    }
}
