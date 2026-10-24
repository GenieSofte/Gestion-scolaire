using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

public class CodesSecoursTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 24, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("K7F3-9QMX-2RTA")]
    [InlineData("k7f3 9qmx 2rta")]
    [InlineData("  K7F39QMX2RTA ")]
    [InlineData("k7f3–9qmx—2rta")]
    public void La_saisie_est_normalisee_quelle_que_soit_la_presentation(string saisie)
    {
        Assert.Equal("K7F39QMX2RTA", CodesSecours.Normaliser(saisie));
    }

    [Fact]
    public void Un_code_brut_s_affiche_par_groupes_de_quatre()
    {
        Assert.Equal("K7F3-9QMX-2RTA", CodesSecours.Formater("K7F39QMX2RTA"));
    }

    [Fact]
    public void L_empreinte_ne_contient_pas_le_code_et_depend_du_compte()
    {
        var utilisateurA = Guid.NewGuid();
        var utilisateurB = Guid.NewGuid();

        var empreinteA = CodesSecours.Empreinte(utilisateurA, "K7F3-9QMX-2RTA");

        Assert.DoesNotContain("K7F3", empreinteA, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(empreinteA, CodesSecours.Empreinte(utilisateurA, "k7f3 9qmx 2rta"));
        Assert.NotEqual(empreinteA, CodesSecours.Empreinte(utilisateurB, "K7F3-9QMX-2RTA"));
    }

    [Fact]
    public void Un_code_correspond_a_son_empreinte_et_pas_un_autre()
    {
        var utilisateurId = Guid.NewGuid();
        var code = new CodeSecours(Guid.NewGuid(), utilisateurId, CodesSecours.Empreinte(utilisateurId, "K7F3-9QMX-2RTA"), Maintenant);

        Assert.True(code.Correspond("k7f39qmx2rta"));
        Assert.False(code.Correspond("K7F3-9QMX-2RTB"));
        Assert.False(code.Correspond(""));
    }

    [Fact]
    public void Un_code_ne_sert_qu_une_seule_fois()
    {
        var utilisateurId = Guid.NewGuid();
        var code = new CodeSecours(Guid.NewGuid(), utilisateurId, CodesSecours.Empreinte(utilisateurId, "K7F3-9QMX-2RTA"), Maintenant);

        code.Utiliser(Maintenant.AddDays(3));

        Assert.Equal(Maintenant.AddDays(3), code.UtiliseLe);
        Assert.False(code.Correspond("K7F3-9QMX-2RTA"));
        Assert.Throws<DomainException>(() => code.Utiliser(Maintenant.AddDays(4)));
    }
}
