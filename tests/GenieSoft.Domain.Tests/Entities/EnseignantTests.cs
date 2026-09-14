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
}
