using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class MotifAbsenceTests
{
    [Fact]
    public void Constructeur_cree_un_motif_systeme_valide()
    {
        var motif = new MotifAbsence("MALADIE", "Maladie", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, motif.Id);
        Assert.Equal("MALADIE", motif.Code);
        Assert.Equal("Maladie", motif.Libelle);
        Assert.True(motif.Systeme);
        Assert.Null(motif.EtablissementId);
    }

    [Fact]
    public void Constructeur_cree_un_motif_personnalise_valide()
    {
        var etablissementId = Guid.NewGuid();
        var motif = new MotifAbsence("SORTIE_SCOLAIRE", "Sortie scolaire", systeme: false, etablissementId: etablissementId);

        Assert.False(motif.Systeme);
        Assert.Equal(etablissementId, motif.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_code_vide()
    {
        Assert.Throws<DomainException>(() => new MotifAbsence("", "Maladie", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_refuse_libelle_vide()
    {
        Assert.Throws<DomainException>(() => new MotifAbsence("MALADIE", "", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new MotifAbsence("MALADIE", "Maladie", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_personnalise_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new MotifAbsence("MALADIE", "Maladie", systeme: false, etablissementId: null));
    }
}
