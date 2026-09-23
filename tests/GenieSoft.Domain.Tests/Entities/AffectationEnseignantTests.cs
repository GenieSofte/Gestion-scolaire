using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class AffectationEnseignantTests
{
    [Fact]
    public void Constructeur_cree_une_affectation_valide()
    {
        var etablissementId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();

        var affectation = new AffectationEnseignant(
            etablissementId, enseignantId, classeId, matiereId, anneeScolaireId,
            coefficient: 3, heuresParSemaine: 4, professeurPrincipal: true);

        Assert.NotEqual(Guid.Empty, affectation.Id);
        Assert.Equal(enseignantId, affectation.EnseignantId);
        Assert.Equal(classeId, affectation.ClasseId);
        Assert.Equal(matiereId, affectation.MatiereId);
        Assert.Equal(anneeScolaireId, affectation.AnneeScolaireId);
        Assert.Equal(3, affectation.Coefficient);
        Assert.Equal(4, affectation.HeuresParSemaine);
        Assert.True(affectation.ProfesseurPrincipal);
    }

    [Fact]
    public void Constructeur_professeur_principal_faux_par_defaut()
    {
        var affectation = new AffectationEnseignant(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.False(affectation.ProfesseurPrincipal);
    }

    [Fact]
    public void Constructeur_refuse_un_identifiant_obligatoire_vide()
    {
        var etablissementId = Guid.NewGuid();
        var valide = Guid.NewGuid();

        Assert.Throws<DomainException>(() => new AffectationEnseignant(etablissementId, Guid.Empty, valide, valide, valide));
        Assert.Throws<DomainException>(() => new AffectationEnseignant(etablissementId, valide, Guid.Empty, valide, valide));
        Assert.Throws<DomainException>(() => new AffectationEnseignant(etablissementId, valide, valide, Guid.Empty, valide));
        Assert.Throws<DomainException>(() => new AffectationEnseignant(etablissementId, valide, valide, valide, Guid.Empty));
    }

    [Theory]
    [InlineData(999.99)]
    [InlineData(-999.99)]
    public void Constructeur_accepte_coefficient_a_la_limite_decimal_5_2(decimal valeur)
    {
        var affectation = new AffectationEnseignant(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), coefficient: valeur);

        Assert.Equal(valeur, affectation.Coefficient);
    }

    [Theory]
    [InlineData(1000.00)]
    [InlineData(-1000.00)]
    public void Constructeur_refuse_coefficient_au_dela_de_la_limite_decimal_5_2(decimal valeur)
    {
        Assert.Throws<DomainException>(() => new AffectationEnseignant(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), coefficient: valeur));
    }

    [Theory]
    [InlineData(999.99)]
    [InlineData(-999.99)]
    public void Constructeur_accepte_heures_par_semaine_a_la_limite_decimal_5_2(decimal valeur)
    {
        var affectation = new AffectationEnseignant(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), heuresParSemaine: valeur);

        Assert.Equal(valeur, affectation.HeuresParSemaine);
    }

    [Theory]
    [InlineData(1000.00)]
    [InlineData(-1000.00)]
    public void Constructeur_refuse_heures_par_semaine_au_dela_de_la_limite_decimal_5_2(decimal valeur)
    {
        Assert.Throws<DomainException>(() => new AffectationEnseignant(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), heuresParSemaine: valeur));
    }
}
