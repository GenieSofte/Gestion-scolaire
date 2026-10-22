using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Point 8.1 de l'audit (PLAN/RECOMMANDATIONS.md) : un créneau ne peut plus être posé sur un
/// moment où sa classe, son enseignant ou sa salle sont déjà pris. Le message dit quelle
/// ressource est en cause, quel jour et quelle plage — jamais un refus générique.
/// </summary>
public class DisponibiliteCreneauxTests
{
    private static readonly Guid Annee = Guid.NewGuid();

    private static CreneauEdtApiDto Creneau(
        Guid classe, Guid enseignant, string? salle, int jour, double debut, double fin, Guid? annee = null) =>
        new(Guid.NewGuid(), classe, Guid.NewGuid(), enseignant, annee ?? Annee, jour,
            TimeSpan.FromHours(debut), TimeSpan.FromHours(fin), salle);

    private static IReadOnlyList<ConflitCreneau> Chercher(
        CreneauEdtApiDto[] existants, Guid classe, Guid enseignant, string? salle, int jour, double debut, double fin,
        Guid? exclure = null, Guid? annee = null) =>
        DisponibiliteCreneaux.Rechercher(
            existants, classe, enseignant, salle, annee ?? Annee, jour, TimeSpan.FromHours(debut), TimeSpan.FromHours(fin), exclure);

    [Fact]
    public void Aucun_conflit_quand_rien_ne_se_chevauche()
    {
        var classe = Guid.NewGuid();
        var enseignant = Guid.NewGuid();
        var existants = new[]
        {
            Creneau(classe, enseignant, "B12", jour: 2, debut: 8, fin: 9),                          // autre jour
            Creneau(classe, enseignant, "B12", jour: 1, debut: 9, fin: 10),                         // juste après
            Creneau(classe, enseignant, "B12", jour: 1, debut: 6, fin: 8),                          // juste avant
            Creneau(classe, enseignant, "B12", jour: 1, debut: 8, fin: 9, annee: Guid.NewGuid()),   // autre année
        };

        Assert.Empty(Chercher(existants, classe, enseignant, "B12", jour: 1, debut: 8, fin: 9));
    }

    [Fact]
    public void La_classe_deja_prise_est_signalee_avec_le_jour_et_la_plage()
    {
        var classe = Guid.NewGuid();
        var existants = new[] { Creneau(classe, Guid.NewGuid(), null, jour: 2, debut: 8, fin: 9.5) };

        var conflit = Assert.Single(Chercher(existants, classe, Guid.NewGuid(), null, jour: 2, debut: 9, fin: 10));

        Assert.Equal(RessourceCreneau.Classe, conflit.Ressource);
        Assert.Equal("Cette classe a déjà un cours mardi de 8h00 à 9h30.", conflit.Message);
        Assert.Same(existants[0], conflit.Existant);
    }

    [Fact]
    public void L_enseignant_deja_pris_est_signale()
    {
        var enseignant = Guid.NewGuid();
        var existants = new[] { Creneau(Guid.NewGuid(), enseignant, null, jour: 5, debut: 14.25, fin: 15) };

        var conflit = Assert.Single(Chercher(existants, Guid.NewGuid(), enseignant, null, jour: 5, debut: 14, fin: 14.5));

        Assert.Equal(RessourceCreneau.Enseignant, conflit.Ressource);
        Assert.Equal("Cet enseignant a déjà un cours vendredi de 14h15 à 15h00.", conflit.Message);
    }

    [Fact]
    public void La_salle_deja_occupee_est_signalee_sans_tenir_compte_de_la_casse_ni_des_espaces()
    {
        var existants = new[] { Creneau(Guid.NewGuid(), Guid.NewGuid(), "Salle B12", jour: 3, debut: 10, fin: 11) };

        var conflit = Assert.Single(Chercher(existants, Guid.NewGuid(), Guid.NewGuid(), "  salle b12 ", jour: 3, debut: 10, fin: 12));

        Assert.Equal(RessourceCreneau.Salle, conflit.Ressource);
        Assert.Equal("La salle « salle b12 » est déjà occupée mercredi de 10h00 à 11h00.", conflit.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Une_salle_non_renseignee_ne_provoque_jamais_de_conflit(string? salle)
    {
        var existants = new[] { Creneau(Guid.NewGuid(), Guid.NewGuid(), salle, jour: 1, debut: 8, fin: 9) };

        Assert.Empty(Chercher(existants, Guid.NewGuid(), Guid.NewGuid(), salle, jour: 1, debut: 8, fin: 9));
    }

    [Fact]
    public void Le_creneau_modifie_n_entre_pas_en_conflit_avec_lui_meme()
    {
        var classe = Guid.NewGuid();
        var enseignant = Guid.NewGuid();
        var existant = Creneau(classe, enseignant, "B12", jour: 1, debut: 8, fin: 9);

        Assert.Empty(Chercher([existant], classe, enseignant, "B12", jour: 1, debut: 8, fin: 9, exclure: existant.Id));
    }

    [Fact]
    public void Un_meme_creneau_en_conflit_sur_plusieurs_ressources_les_signale_toutes()
    {
        var classe = Guid.NewGuid();
        var enseignant = Guid.NewGuid();
        var existants = new[] { Creneau(classe, enseignant, "B12", jour: 1, debut: 8, fin: 9) };

        var conflits = Chercher(existants, classe, enseignant, "B12", jour: 1, debut: 8, fin: 9);

        Assert.Equal(
            new[] { RessourceCreneau.Classe, RessourceCreneau.Enseignant, RessourceCreneau.Salle },
            conflits.Select(c => c.Ressource).ToArray());
    }

    [Fact]
    public void Le_chevauchement_partiel_et_l_inclusion_sont_detectes()
    {
        var classe = Guid.NewGuid();
        var existants = new[] { Creneau(classe, Guid.NewGuid(), null, jour: 1, debut: 8, fin: 10) };

        Assert.Single(Chercher(existants, classe, Guid.NewGuid(), null, jour: 1, debut: 9, fin: 11));   // déborde après
        Assert.Single(Chercher(existants, classe, Guid.NewGuid(), null, jour: 1, debut: 7, fin: 8.25)); // déborde avant
        Assert.Single(Chercher(existants, classe, Guid.NewGuid(), null, jour: 1, debut: 8.5, fin: 9));  // inclus
        Assert.Single(Chercher(existants, classe, Guid.NewGuid(), null, jour: 1, debut: 7, fin: 11));   // englobe
    }

    [Fact]
    public void Plusieurs_cours_en_conflit_sur_la_meme_ressource_le_message_cite_le_premier_dans_l_ordre_horaire()
    {
        var classe = Guid.NewGuid();
        var existants = new[]
        {
            Creneau(classe, Guid.NewGuid(), null, jour: 1, debut: 9, fin: 10),
            Creneau(classe, Guid.NewGuid(), null, jour: 1, debut: 8, fin: 9),
        };

        var conflit = Assert.Single(Chercher(existants, classe, Guid.NewGuid(), null, jour: 1, debut: 8, fin: 10));

        Assert.Equal("Cette classe a déjà un cours lundi de 8h00 à 9h00.", conflit.Message);
    }

    [Fact]
    public void ConflitsParCreneau_signale_les_deux_cotes_d_une_collision_et_ignore_le_reste()
    {
        var enseignant = Guid.NewGuid();
        var a = Creneau(Guid.NewGuid(), enseignant, "B1", jour: 1, debut: 8, fin: 9);
        var b = Creneau(Guid.NewGuid(), enseignant, "B2", jour: 1, debut: 8.5, fin: 9.5);
        var seul = Creneau(Guid.NewGuid(), Guid.NewGuid(), "B3", jour: 1, debut: 8, fin: 9);

        var conflits = DisponibiliteCreneaux.ConflitsParCreneau([a, b, seul]);

        Assert.Equal(2, conflits.Count);
        Assert.Contains("Cet enseignant a déjà un cours lundi de 8h30 à 9h30.", conflits[a.Id]);
        Assert.Contains("Cet enseignant a déjà un cours lundi de 8h00 à 9h00.", conflits[b.Id]);
        Assert.DoesNotContain(seul.Id, conflits.Keys);
    }

    [Fact]
    public void ConflitsParCreneau_est_vide_quand_l_emploi_du_temps_est_sain()
    {
        var classe = Guid.NewGuid();
        var enseignant = Guid.NewGuid();
        var creneaux = new[]
        {
            Creneau(classe, enseignant, "B1", jour: 1, debut: 8, fin: 9),
            Creneau(classe, enseignant, "B1", jour: 1, debut: 9, fin: 10),
            Creneau(classe, enseignant, "B1", jour: 2, debut: 8, fin: 9),
        };

        Assert.Empty(DisponibiliteCreneaux.ConflitsParCreneau(creneaux));
    }
}
