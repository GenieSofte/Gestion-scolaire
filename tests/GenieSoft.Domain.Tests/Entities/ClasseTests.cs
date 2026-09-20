using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class ClasseTests
{
    [Fact]
    public void Constructeur_cree_une_classe_valide_sans_filiere()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();

        var classe = new Classe(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General);

        Assert.NotEqual(Guid.Empty, classe.Id);
        Assert.Equal(etablissementId, classe.EtablissementId);
        Assert.Equal("6ème A", classe.Nom);
        Assert.Equal(niveauClasseId, classe.NiveauClasseId);
        Assert.Equal(anneeScolaireId, classe.AnneeScolaireId);
        Assert.Equal(Cycle.College, classe.Cycle);
        Assert.Equal(TypeEnseignement.General, classe.TypeEnseignement);
        Assert.Null(classe.FiliereId);
        Assert.Null(classe.Capacite);
    }

    [Fact]
    public void Constructeur_accepte_une_filiere_et_une_capacite()
    {
        var filiereId = Guid.NewGuid();

        var classe = new Classe(
            Guid.NewGuid(), "Terminale C", Guid.NewGuid(), Guid.NewGuid(),
            Cycle.Lycee, TypeEnseignement.General, filiereId: filiereId, capacite: 45);

        Assert.Equal(filiereId, classe.FiliereId);
        Assert.Equal(45, classe.Capacite);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_vide()
    {
        Assert.Throws<DomainException>(() => new Classe(
            Guid.NewGuid(), "", Guid.NewGuid(), Guid.NewGuid(), Cycle.Primaire, TypeEnseignement.General));
    }

    [Fact]
    public void Constructeur_refuse_un_niveau_de_classe_ou_une_annee_scolaire_vide()
    {
        Assert.Throws<DomainException>(() => new Classe(
            Guid.NewGuid(), "6ème A", Guid.Empty, Guid.NewGuid(), Cycle.College, TypeEnseignement.General));
        Assert.Throws<DomainException>(() => new Classe(
            Guid.NewGuid(), "6ème A", Guid.NewGuid(), Guid.Empty, Cycle.College, TypeEnseignement.General));
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_plus_de_100_caracteres()
    {
        var nomTropLong = new string('A', 101);

        Assert.Throws<DomainException>(() => new Classe(
            Guid.NewGuid(), nomTropLong, Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_100_caracteres()
    {
        var nomLimite = new string('A', 100);

        var classe = new Classe(
            Guid.NewGuid(), nomLimite, Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General);

        Assert.Equal(nomLimite, classe.Nom);
    }

    [Fact]
    public void Constructeur_refuse_une_capacite_nulle_ou_negative()
    {
        Assert.Throws<DomainException>(() => new Classe(
            Guid.NewGuid(), "6ème A", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General, capacite: 0));
        Assert.Throws<DomainException>(() => new Classe(
            Guid.NewGuid(), "6ème A", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General, capacite: -1));
    }
}
