using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class PeriodeEdtTests
{
    private static readonly Guid Ecole = Guid.NewGuid();
    private static readonly Guid Classe = Guid.NewGuid();
    private static readonly Guid Annee = Guid.NewGuid();

    private static PeriodeEdt Periode(int jourDebut, int jourFin, Guid? classe = null) =>
        new(Ecole, classe ?? Classe, Annee, new DateTime(2026, 11, jourDebut), new DateTime(2026, 11, jourFin), null);

    [Fact]
    public void La_fin_avant_le_debut_est_refusee() =>
        Assert.Throws<DomainException>(() => Periode(10, 9));

    [Fact]
    public void Une_periode_d_un_seul_jour_est_acceptee() => Assert.True(Periode(9, 9).Contient(new DateTime(2026, 11, 9)));

    [Fact]
    public void Deux_periodes_qui_se_touchent_par_une_borne_se_chevauchent() =>
        Assert.Throws<DomainException>(() => PeriodeEdt.VerifierSansChevauchement(Periode(13, 20), [Periode(9, 13)]));

    [Fact]
    public void Semaines_consecutives_classe_differente_ou_periode_archivee_ne_se_chevauchent_pas()
    {
        var archivee = Periode(16, 20);
        archivee.MarquerSupprime(null, DateTime.UtcNow);

        PeriodeEdt.VerifierSansChevauchement(Periode(16, 20), [Periode(9, 13), Periode(16, 20, Guid.NewGuid()), archivee]);
    }

    [Fact]
    public void La_periode_doit_tenir_dans_l_annee_scolaire()
    {
        var annee = new AnneeScolaire(Ecole, "2026-2027", new DateTime(2026, 10, 1), new DateTime(2027, 6, 30));

        PeriodeEdt.VerifierDansAnnee(new DateTime(2026, 10, 1), new DateTime(2027, 6, 30), annee);
        Assert.Throws<DomainException>(() => PeriodeEdt.VerifierDansAnnee(new DateTime(2026, 9, 30), new DateTime(2026, 10, 5), annee));
        Assert.Throws<DomainException>(() => PeriodeEdt.VerifierDansAnnee(new DateTime(2027, 6, 1), new DateTime(2027, 7, 1), annee));
    }

    [Theory]
    [InlineData(9, 13, 7)]   // lundi-vendredi → lundi suivant
    [InlineData(9, 15, 7)]   // semaine complète
    [InlineData(9, 22, 14)]  // deux semaines
    public void Le_decalage_vers_la_suivante_est_arrondi_a_la_semaine(int debut, int fin, int jours) =>
        Assert.Equal(TimeSpan.FromDays(jours), Periode(debut, fin).DecalageVersSuivante());

    [Fact]
    public void L_identifiant_annee_entiere_est_deterministe_et_calculable_en_sql()
    {
        var classe = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var annee = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        Assert.Equal(Guid.Parse("11111111-2222-3333-4444-eeeeeeeeeeee"), PeriodeEdt.IdAnneeEntiere(classe, annee));
        Assert.Equal(PeriodeEdt.IdAnneeEntiere(classe, annee), PeriodeEdt.IdAnneeEntiere(classe, annee));
    }

    [Fact]
    public void Un_creneau_doit_etre_de_la_classe_de_sa_periode()
    {
        var periode = Periode(9, 13);
        var bon = new CreneauEdt(Ecole, Classe, Guid.NewGuid(), Guid.NewGuid(), Annee, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null, periode.Id);
        var autreClasse = new CreneauEdt(Ecole, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Annee, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null, periode.Id);

        CreneauEdt.VerifierPeriode(bon, periode);
        Assert.Throws<DomainException>(() => CreneauEdt.VerifierPeriode(autreClasse, periode));
        Assert.Throws<DomainException>(() => CreneauEdt.VerifierPeriode(bon, null));
    }

    private static PeriodeEdt Annuelle() => new(Ecole, Classe, Annee, new DateTime(2026, 9, 1), new DateTime(2027, 6, 30), PeriodeEdt.LibelleAnneeEntiere);

    [Fact]
    public void Une_semaine_personnalisee_peut_etre_dans_l_annee_entiere() =>
        PeriodeEdt.VerifierSansChevauchement(Periode(16, 21), [Annuelle()]);

    [Fact]
    public void Deux_periodes_longues_ou_deux_semaines_qui_se_recoupent_restent_refusees()
    {
        Assert.Throws<DomainException>(() => PeriodeEdt.VerifierSansChevauchement(
            new PeriodeEdt(Ecole, Classe, Annee, new DateTime(2026, 11, 1), new DateTime(2027, 2, 28), "T2"), [Annuelle()]));
        Assert.Throws<DomainException>(() => PeriodeEdt.VerifierSansChevauchement(Periode(16, 21), [Periode(20, 25), Annuelle()]));
    }
}
