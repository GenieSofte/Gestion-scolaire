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
}
