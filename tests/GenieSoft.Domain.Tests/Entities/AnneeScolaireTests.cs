using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class AnneeScolaireTests
{
    [Fact]
    public void Constructeur_cree_une_annee_scolaire_valide()
    {
        var etablissementId = Guid.NewGuid();
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

        var annee = new AnneeScolaire(etablissementId, "2026-2027", debut, fin);

        Assert.NotEqual(Guid.Empty, annee.Id);
        Assert.Equal(etablissementId, annee.EtablissementId);
        Assert.Equal("2026-2027", annee.Libelle);
        Assert.Equal(debut, annee.DateDebut);
        Assert.Equal(fin, annee.DateFin);
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_vide()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

        Assert.Throws<DomainException>(() => new AnneeScolaire(Guid.NewGuid(), "", debut, fin));
    }

    [Fact]
    public void Constructeur_refuse_une_date_de_fin_anterieure_ou_egale_a_la_date_de_debut()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        Assert.Throws<DomainException>(() => new AnneeScolaire(Guid.NewGuid(), "2026-2027", debut, debut));
        Assert.Throws<DomainException>(() => new AnneeScolaire(Guid.NewGuid(), "2026-2027", debut, debut.AddDays(-1)));
    }

    [Fact]
    public void Constructeur_accepte_un_libelle_de_exactement_50_caracteres()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);
        var libelle = new string('a', 50);

        var annee = new AnneeScolaire(Guid.NewGuid(), libelle, debut, fin);

        Assert.Equal(libelle, annee.Libelle);
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_de_51_caracteres()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);
        var libelle = new string('a', 51);

        Assert.Throws<DomainException>(() => new AnneeScolaire(Guid.NewGuid(), libelle, debut, fin));
    }

    [Fact]
    public void Constructeur_normalise_les_dates_en_kind_utc_quel_que_soit_le_kind_recu()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var fin = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Unspecified);

        var annee = new AnneeScolaire(Guid.NewGuid(), "2026-2027", debut, fin);

        Assert.Equal(DateTimeKind.Utc, annee.DateDebut.Kind);
        Assert.Equal(DateTimeKind.Utc, annee.DateFin.Kind);
        Assert.Equal(debut.Ticks, annee.DateDebut.Ticks);
        Assert.Equal(fin.Ticks, annee.DateFin.Ticks);
    }
}
