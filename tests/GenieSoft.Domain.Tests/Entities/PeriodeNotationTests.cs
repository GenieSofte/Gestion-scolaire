using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class PeriodeNotationTests
{
    [Fact]
    public void Constructeur_cree_une_periode_non_cloturee_et_non_en_cours_par_defaut()
    {
        var etablissementId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);

        var periode = new PeriodeNotation(etablissementId, anneeScolaireId, "1er trimestre", debut, fin);

        Assert.NotEqual(Guid.Empty, periode.Id);
        Assert.Equal(anneeScolaireId, periode.AnneeScolaireId);
        Assert.Equal("1er trimestre", periode.Nom);
        Assert.Equal(debut, periode.DateDebut);
        Assert.Equal(fin, periode.DateFin);
        Assert.False(periode.Cloturee);
        Assert.False(periode.EnCours);
    }

    [Fact]
    public void Constructeur_normalise_les_dates_en_kind_utc_quel_que_soit_le_kind_recu()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var fin = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Unspecified);

        var periode = new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "1er trimestre", debut, fin);

        Assert.Equal(DateTimeKind.Utc, periode.DateDebut.Kind);
        Assert.Equal(DateTimeKind.Utc, periode.DateFin.Kind);
        Assert.Equal(debut.Ticks, periode.DateDebut.Ticks);
        Assert.Equal(fin.Ticks, periode.DateFin.Ticks);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_vide()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);
        Assert.Throws<DomainException>(() => new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "", debut, fin));
    }

    [Fact]
    public void Constructeur_refuse_une_date_de_fin_anterieure_ou_egale_a_la_date_de_debut()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.Throws<DomainException>(() => new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "1er trimestre", debut, debut));
        Assert.Throws<DomainException>(() => new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "1er trimestre", debut, debut.AddDays(-1)));
    }

    [Fact]
    public void Constructeur_refuse_une_annee_scolaire_vide()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);
        Assert.Throws<DomainException>(() => new PeriodeNotation(Guid.NewGuid(), Guid.Empty, "1er trimestre", debut, fin));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_50_caracteres()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);
        var nom = new string('a', 50);
        var periode = new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), nom, debut, fin);
        Assert.Equal(nom, periode.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_51_caracteres()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);
        var nom = new string('a', 51);
        Assert.Throws<DomainException>(() => new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), nom, debut, fin));
    }

    [Fact]
    public void Modifier_met_a_jour_le_nom_et_les_dates()
    {
        var periode = new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "1er trimestre",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));
        var nouveauDebut = new DateTime(2026, 9, 5, 0, 0, 0, DateTimeKind.Utc);
        var nouveauFin = new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);
        var maintenant = DateTime.UtcNow;

        periode.Modifier("Trimestre 1", nouveauDebut, nouveauFin, maintenant);

        Assert.Equal("Trimestre 1", periode.Nom);
        Assert.Equal(nouveauDebut, periode.DateDebut);
        Assert.Equal(nouveauFin, periode.DateFin);
        Assert.Equal(maintenant, periode.DateModification);
    }

    [Fact]
    public void Modifier_refuse_un_nom_vide()
    {
        var periode = new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "1er trimestre",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));

        Assert.Throws<DomainException>(() => periode.Modifier("", periode.DateDebut, periode.DateFin, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_une_date_de_fin_anterieure_ou_egale_a_la_date_de_debut()
    {
        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var periode = new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "1er trimestre", debut, new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));

        Assert.Throws<DomainException>(() => periode.Modifier("1er trimestre", debut, debut, DateTime.UtcNow));
    }

    [Fact]
    public void MarquerSupprime_archive_la_periode()
    {
        var periode = new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "1er trimestre",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));
        var utilisateurId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        periode.MarquerSupprime(utilisateurId, maintenant);

        Assert.True(periode.EstSupprime);
        Assert.Equal(maintenant, periode.SupprimeLe);
        Assert.Equal(utilisateurId, periode.SupprimeParId);
    }

    // ---------- EstEnCoursLe : « en cours » est CALCULÉ d'après les dates (RAPPORT.md §96, Phase 1) ----------

    [Theory]
    [InlineData(2026, 9, 1, true)]    // premier jour
    [InlineData(2026, 10, 15, true)]
    [InlineData(2026, 12, 20, true)]  // dernier jour, quelle que soit l'heure
    [InlineData(2026, 8, 31, false)]
    [InlineData(2026, 12, 21, false)]
    public void EstEnCoursLe_est_vrai_du_premier_au_dernier_jour_inclus(int annee, int mois, int jour, bool attendu)
    {
        var periode = new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "T1",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(attendu, periode.EstEnCoursLe(new DateTime(annee, mois, jour, 17, 45, 0)));
    }

    [Fact]
    public void EstEnCoursLe_tolere_une_date_enregistree_la_veille_a_23h()
    {
        // Avant le correctif des dates de calendrier, 01/09 pouvait être enregistré « 31/08 à 23:00 UTC ».
        var periode = new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "T1",
            new DateTime(2026, 8, 31, 23, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 19, 23, 0, 0, DateTimeKind.Utc));

        Assert.True(periode.EstEnCoursLe(new DateTime(2026, 9, 1)));
        Assert.False(periode.EstEnCoursLe(new DateTime(2026, 8, 31)));
        Assert.True(periode.EstEnCoursLe(new DateTime(2026, 12, 20)));
    }
}
