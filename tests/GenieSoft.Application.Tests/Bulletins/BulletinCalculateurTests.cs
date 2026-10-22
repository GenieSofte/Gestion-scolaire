using GenieSoft.Application.Bulletins;
using Xunit;

namespace GenieSoft.Application.Tests.Bulletins;

public class BulletinCalculateurTests
{
    [Fact]
    public void CalculerLignesParMatiere_calcule_moyenne_de_classe_et_classement_par_matiere()
    {
        var matiereA = Guid.NewGuid();
        var eleve1 = Guid.NewGuid();
        var eleve2 = Guid.NewGuid();
        var moyennes = new Dictionary<Guid, IReadOnlyDictionary<Guid, decimal>>
        {
            [eleve1] = new Dictionary<Guid, decimal> { [matiereA] = 16m },
            [eleve2] = new Dictionary<Guid, decimal> { [matiereA] = 10m }
        };

        var resultat = BulletinCalculateur.CalculerLignesParMatiere(moyennes);

        var ligneEleve1 = resultat[eleve1].Single();
        var ligneEleve2 = resultat[eleve2].Single();
        Assert.Equal(13m, ligneEleve1.MoyenneClasse);
        Assert.Equal(13m, ligneEleve2.MoyenneClasse);
        Assert.Equal(1, ligneEleve1.RangMatiere);
        Assert.Equal(2, ligneEleve2.RangMatiere);
    }

    [Fact]
    public void CalculerLignesParMatiere_donne_le_meme_rang_aux_ex_aequo()
    {
        var matiereA = Guid.NewGuid();
        var eleveMin = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var eleveMax = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var moyennes = new Dictionary<Guid, IReadOnlyDictionary<Guid, decimal>>
        {
            [eleveMax] = new Dictionary<Guid, decimal> { [matiereA] = 14m },
            [eleveMin] = new Dictionary<Guid, decimal> { [matiereA] = 14m }
        };

        var resultat = BulletinCalculateur.CalculerLignesParMatiere(moyennes);

        // Égalité : même rang pour les deux, plus de départage par identifiant (RAPPORT.md §114, F2).
        Assert.Equal(1, resultat[eleveMin].Single().RangMatiere);
        Assert.Equal(1, resultat[eleveMax].Single().RangMatiere);
    }

    [Fact]
    public void CalculerLignesParMatiere_exclut_du_classement_les_eleves_sans_moyenne_dans_cette_matiere()
    {
        var matiereA = Guid.NewGuid();
        var matiereB = Guid.NewGuid();
        var eleve1 = Guid.NewGuid();
        var eleve2 = Guid.NewGuid();
        var moyennes = new Dictionary<Guid, IReadOnlyDictionary<Guid, decimal>>
        {
            [eleve1] = new Dictionary<Guid, decimal> { [matiereA] = 12m, [matiereB] = 8m },
            [eleve2] = new Dictionary<Guid, decimal> { [matiereA] = 15m }
        };

        var resultat = BulletinCalculateur.CalculerLignesParMatiere(moyennes);

        Assert.Equal(2, resultat[eleve1].Count);
        Assert.Single(resultat[eleve2]);
        var ligneMatiereBEleve1 = resultat[eleve1].Single(l => l.MatiereId == matiereB);
        Assert.Equal(8m, ligneMatiereBEleve1.MoyenneClasse);
        Assert.Equal(1, ligneMatiereBEleve1.RangMatiere);
    }

    [Fact]
    public void CalculerLignesParMatiere_retourne_vide_pour_un_roster_vide()
    {
        var resultat = BulletinCalculateur.CalculerLignesParMatiere(new Dictionary<Guid, IReadOnlyDictionary<Guid, decimal>>());

        Assert.Empty(resultat);
    }

    [Fact]
    public void CalculerMoyenneClasseGenerale_ignore_les_valeurs_nulles()
    {
        var resultat = BulletinCalculateur.CalculerMoyenneClasseGenerale(new decimal?[] { 12m, null, 16m });

        Assert.Equal(14m, resultat);
    }

    [Fact]
    public void CalculerMoyenneClasseGenerale_retourne_null_si_aucune_valeur()
    {
        var resultat = BulletinCalculateur.CalculerMoyenneClasseGenerale(new decimal?[] { null, null });

        Assert.Null(resultat);
    }

    [Theory]
    [InlineData(18, "Félicitations")]
    [InlineData(16, "Félicitations")]
    [InlineData(15, "Encouragements")]
    [InlineData(14, "Encouragements")]
    [InlineData(13, "Satisfaisant")]
    [InlineData(12, "Satisfaisant")]
    [InlineData(11, "Passable")]
    [InlineData(10, "Passable")]
    [InlineData(9, "Insuffisant")]
    [InlineData(0, "Insuffisant")]
    public void CalculerAppreciation_applique_les_seuils_standard(decimal moyenne, string attendu)
    {
        Assert.Equal(attendu, BulletinCalculateur.CalculerAppreciation(moyenne));
    }
}
