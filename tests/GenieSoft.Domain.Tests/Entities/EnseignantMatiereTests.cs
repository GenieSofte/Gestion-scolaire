using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class EnseignantMatiereTests
{
    [Fact]
    public void Constructeur_cree_une_liaison_valide()
    {
        var etablissementId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();

        var liaison = new EnseignantMatiere(etablissementId, enseignantId, matiereId);

        Assert.NotEqual(Guid.Empty, liaison.Id);
        Assert.Equal(etablissementId, liaison.EtablissementId);
        Assert.Equal(enseignantId, liaison.EnseignantId);
        Assert.Equal(matiereId, liaison.MatiereId);
    }

    [Fact]
    public void Constructeur_refuse_un_enseignant_vide()
    {
        Assert.Throws<DomainException>(() => new EnseignantMatiere(Guid.NewGuid(), Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_une_matiere_vide()
    {
        Assert.Throws<DomainException>(() => new EnseignantMatiere(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty));
    }
}
