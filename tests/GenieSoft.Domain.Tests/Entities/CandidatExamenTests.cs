using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class CandidatExamenTests
{
    [Fact]
    public void Constructeur_cree_un_candidat_en_attente()
    {
        var candidat = new CandidatExamen(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.NotEqual(Guid.Empty, candidat.Id);
        Assert.Equal(ResultatExamen.EnAttente, candidat.Resultat);
    }

    [Fact]
    public void Constructeur_refuse_session_examen_vide()
    {
        Assert.Throws<DomainException>(() => new CandidatExamen(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new CandidatExamen(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_classe_vide()
    {
        Assert.Throws<DomainException>(() => new CandidatExamen(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void DefinirResultat_met_a_jour_le_resultat()
    {
        var candidat = new CandidatExamen(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var maintenant = DateTime.UtcNow;

        candidat.DefinirResultat(ResultatExamen.Admis, maintenant);

        Assert.Equal(ResultatExamen.Admis, candidat.Resultat);
        Assert.Equal(maintenant, candidat.DateModification);
    }
}
