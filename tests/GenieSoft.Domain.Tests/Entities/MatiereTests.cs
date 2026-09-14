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
}
