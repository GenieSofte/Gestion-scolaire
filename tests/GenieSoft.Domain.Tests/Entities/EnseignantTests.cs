using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class EnseignantTests
{
    [Fact]
    public void Constructeur_cree_un_enseignant_actif_par_defaut()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();

        var enseignant = new Enseignant(etablissementId, "Amadou", "Ibrahim", statutId);

        Assert.NotEqual(Guid.Empty, enseignant.Id);
        Assert.Equal(etablissementId, enseignant.EtablissementId);
        Assert.Equal("Amadou", enseignant.Prenom);
        Assert.Equal("Ibrahim", enseignant.Nom);
        Assert.Equal(statutId, enseignant.StatutEnseignantId);
        Assert.True(enseignant.Actif);
        Assert.Null(enseignant.CodeEnseignant);
    }

    [Fact]
    public void Constructeur_accepte_les_champs_optionnels()
    {
        var enseignant = new Enseignant(
            Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(),
            codeEnseignant: "ENS-001", sexe: "M", telephone: "90000000",
            qualification: "CAPES", specialite: "Mathématiques");

        Assert.Equal("ENS-001", enseignant.CodeEnseignant);
        Assert.Equal("M", enseignant.Sexe);
        Assert.Equal("90000000", enseignant.Telephone);
        Assert.Equal("CAPES", enseignant.Qualification);
        Assert.Equal("Mathématiques", enseignant.Specialite);
    }

    [Fact]
    public void Constructeur_refuse_un_prenom_ou_nom_vide()
    {
        var statutId = Guid.NewGuid();
        Assert.Throws<DomainException>(() => new Enseignant(Guid.NewGuid(), "", "Ibrahim", statutId));
        Assert.Throws<DomainException>(() => new Enseignant(Guid.NewGuid(), "Amadou", "", statutId));
    }

    [Fact]
    public void Constructeur_refuse_un_statut_enseignant_vide()
    {
        Assert.Throws<DomainException>(() => new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.Empty));
    }

    [Fact]
    public void Constructeur_refuse_un_prenom_de_plus_de_100_caracteres()
    {
        var prenomTropLong = new string('A', 101);

        Assert.Throws<DomainException>(() => new Enseignant(Guid.NewGuid(), prenomTropLong, "Ibrahim", Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_accepte_un_prenom_de_exactement_100_caracteres()
    {
        var prenomLimite = new string('A', 100);

        var enseignant = new Enseignant(Guid.NewGuid(), prenomLimite, "Ibrahim", Guid.NewGuid());

        Assert.Equal(prenomLimite, enseignant.Prenom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_plus_de_100_caracteres()
    {
        var nomTropLong = new string('A', 101);

        Assert.Throws<DomainException>(() => new Enseignant(Guid.NewGuid(), "Amadou", nomTropLong, Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_un_code_enseignant_de_plus_de_50_caracteres()
    {
        var codeTropLong = new string('A', 51);

        Assert.Throws<DomainException>(() => new Enseignant(
            Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), codeEnseignant: codeTropLong));
    }

    [Fact]
    public void Constructeur_refuse_un_sexe_de_plus_de_10_caracteres()
    {
        var sexeTropLong = new string('A', 11);

        Assert.Throws<DomainException>(() => new Enseignant(
            Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), sexe: sexeTropLong));
    }

    [Fact]
    public void Constructeur_refuse_un_telephone_de_plus_de_30_caracteres()
    {
        var telephoneTropLong = new string('1', 31);

        Assert.Throws<DomainException>(() => new Enseignant(
            Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), telephone: telephoneTropLong));
    }

    [Fact]
    public void Constructeur_refuse_une_qualification_de_plus_de_100_caracteres()
    {
        var qualificationTropLongue = new string('A', 101);

        Assert.Throws<DomainException>(() => new Enseignant(
            Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), qualification: qualificationTropLongue));
    }

    [Fact]
    public void Constructeur_refuse_une_specialite_de_plus_de_100_caracteres()
    {
        var specialiteTropLongue = new string('A', 101);

        Assert.Throws<DomainException>(() => new Enseignant(
            Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), specialite: specialiteTropLongue));
    }
}
