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
            qualification: "CAPES", specialite: "Mathématiques", email: "amadou@ecole.ne");

        Assert.Equal("ENS-001", enseignant.CodeEnseignant);
        Assert.Equal("M", enseignant.Sexe);
        Assert.Equal("90000000", enseignant.Telephone);
        Assert.Equal("CAPES", enseignant.Qualification);
        Assert.Equal("Mathématiques", enseignant.Specialite);
        Assert.Equal("amadou@ecole.ne", enseignant.Email);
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

    [Fact]
    public void Constructeur_refuse_un_email_de_plus_de_150_caracteres()
    {
        var emailTropLong = new string('a', 151);

        Assert.Throws<DomainException>(() => new Enseignant(
            Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), email: emailTropLong));
    }

    [Fact]
    public void Modifier_met_a_jour_les_champs_et_lhorodatage()
    {
        var enseignant = new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid());
        var nouveauStatutId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        enseignant.Modifier("Moussa", "Garba", nouveauStatutId, "M", "91000000", "Licence", "Physique", "moussa@ecole.ne", "NE-1234567", 8, maintenant);

        Assert.Equal("Moussa", enseignant.Prenom);
        Assert.Equal("Garba", enseignant.Nom);
        Assert.Equal(nouveauStatutId, enseignant.StatutEnseignantId);
        Assert.Equal("M", enseignant.Sexe);
        Assert.Equal("91000000", enseignant.Telephone);
        Assert.Equal("Licence", enseignant.Qualification);
        Assert.Equal("Physique", enseignant.Specialite);
        Assert.Equal("moussa@ecole.ne", enseignant.Email);
        Assert.Equal("NE-1234567", enseignant.NumeroCarteIdentite);
        Assert.Equal(8, enseignant.AnneesExperience);
        Assert.Equal(maintenant, enseignant.DateModification);
    }

    [Fact]
    public void Modifier_refuse_un_email_de_plus_de_150_caracteres()
    {
        var enseignant = new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid());
        var emailTropLong = new string('a', 151);

        Assert.Throws<DomainException>(() => enseignant.Modifier(
            "Amadou", "Ibrahim", Guid.NewGuid(), null, null, null, null, emailTropLong, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_un_prenom_ou_nom_vide()
    {
        var enseignant = new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid());

        Assert.Throws<DomainException>(() => enseignant.Modifier(
            "", "Ibrahim", Guid.NewGuid(), null, null, null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Le_numero_de_carte_d_identite_et_les_annees_d_experience_sont_facultatifs()
    {
        var sans = new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid());
        var avec = new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), numeroCarteIdentite: "NE-1234567", anneesExperience: 0);

        Assert.Null(sans.NumeroCarteIdentite);
        Assert.Null(sans.AnneesExperience);
        Assert.Equal("NE-1234567", avec.NumeroCarteIdentite);
        Assert.Equal(0, avec.AnneesExperience);
    }

    [Fact]
    public void Un_numero_de_carte_d_identite_de_plus_de_50_caracteres_est_refuse()
    {
        var tropLong = new string('1', 51);
        var enseignant = new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid());

        Assert.Throws<DomainException>(() => new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), numeroCarteIdentite: tropLong));
        Assert.Throws<DomainException>(() => enseignant.Modifier(
            "Amadou", "Ibrahim", Guid.NewGuid(), null, null, null, null, null, tropLong, null, DateTime.UtcNow));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(61)]
    public void Des_annees_d_experience_hors_de_0_a_60_sont_refusees(int annees)
    {
        var enseignant = new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid());

        Assert.Throws<DomainException>(() => new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), anneesExperience: annees));
        Assert.Throws<DomainException>(() => enseignant.Modifier(
            "Amadou", "Ibrahim", Guid.NewGuid(), null, null, null, null, null, null, annees, DateTime.UtcNow));
    }

    [Fact]
    public void Un_numero_de_carte_d_identite_vide_est_enregistre_comme_absent()
    {
        var enseignant = new Enseignant(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), numeroCarteIdentite: "  NE-1234567 ");

        enseignant.Modifier("Amadou", "Ibrahim", Guid.NewGuid(), null, null, null, null, null, "   ", 3, DateTime.UtcNow);

        Assert.Null(enseignant.NumeroCarteIdentite);
    }
}
