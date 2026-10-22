using System;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Point 7.1 de l'audit : la carte « Emploi du temps » de la fiche classe affichait « 20 h de cours
/// par semaine, du lundi au vendredi » en dur, quelle que soit la classe. Le résumé est désormais
/// calculé depuis les vrais créneaux : volume horaire de la semaine et jours occupés.
/// </summary>
public class ResumeEmploiDuTempsClasseTests
{
    private static CreneauEdtApiDto Cours(int jour, double debut, double fin) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), jour,
            TimeSpan.FromHours(debut), TimeSpan.FromHours(fin), null);

    [Fact]
    public void Sans_creneau_la_carte_dit_qu_aucun_cours_n_est_programme()
    {
        Assert.Equal("Aucun cours programmé pour le moment.", ResumeEmploiDuTempsClasse.Rediger([]));
    }

    [Fact]
    public void Vingt_heures_du_lundi_au_vendredi()
    {
        var creneaux = Enumerable.Range(1, 5).SelectMany(j => new[] { Cours(j, 8, 10), Cours(j, 10, 12) }).ToArray();

        Assert.Equal("20 h de cours par semaine, du lundi au vendredi.", ResumeEmploiDuTempsClasse.Rediger(creneaux));
    }

    [Fact]
    public void Le_volume_est_celui_de_la_classe_pas_un_chiffre_fige()
    {
        var creneaux = new[] { Cours(1, 8, 9), Cours(2, 8, 9), Cours(3, 8, 9) };

        Assert.Equal("3 h de cours par semaine, du lundi au mercredi.", ResumeEmploiDuTempsClasse.Rediger(creneaux));
    }

    [Theory]
    [InlineData(8, 9.5, "1 h 30 de cours par semaine, le lundi.")]
    [InlineData(8, 8.75, "45 min de cours par semaine, le lundi.")]
    [InlineData(8, 9, "1 h de cours par semaine, le lundi.")]
    [InlineData(8, 9.0833333333, "1 h 05 de cours par semaine, le lundi.")]
    public void Le_volume_s_ecrit_en_heures_et_minutes(double debut, double fin, string attendu)
    {
        Assert.Equal(attendu, ResumeEmploiDuTempsClasse.Rediger([Cours(1, debut, fin)]));
    }

    [Fact]
    public void Des_jours_qui_ne_se_suivent_pas_sont_enumeres()
    {
        var creneaux = new[] { Cours(1, 8, 10), Cours(3, 8, 10), Cours(5, 8, 10) };

        Assert.Equal("6 h de cours par semaine, le lundi, le mercredi et le vendredi.", ResumeEmploiDuTempsClasse.Rediger(creneaux));
    }

    [Fact]
    public void Deux_jours_consecutifs_ne_font_pas_une_plage()
    {
        var creneaux = new[] { Cours(1, 8, 9), Cours(2, 8, 9) };

        Assert.Equal("2 h de cours par semaine, le lundi et le mardi.", ResumeEmploiDuTempsClasse.Rediger(creneaux));
    }

    [Fact]
    public void Une_serie_interrompue_est_enumeree_en_entier()
    {
        var creneaux = new[] { Cours(1, 8, 9), Cours(2, 8, 9), Cours(3, 8, 9), Cours(5, 8, 9) };

        Assert.Equal("4 h de cours par semaine, le lundi, le mardi, le mercredi et le vendredi.", ResumeEmploiDuTempsClasse.Rediger(creneaux));
    }

    [Fact]
    public void Le_samedi_et_le_dimanche_comptent_comme_les_autres_jours()
    {
        var creneaux = Enumerable.Range(1, 7).Select(j => Cours(j, 8, 9)).ToArray();

        Assert.Equal("7 h de cours par semaine, du lundi au dimanche.", ResumeEmploiDuTempsClasse.Rediger(creneaux));
    }

    [Fact]
    public void Deux_cours_qui_se_chevauchent_ne_comptent_leur_recouvrement_qu_une_fois()
    {
        var creneaux = new[] { Cours(1, 8, 9), Cours(1, 8.5, 9.5) };

        Assert.Equal("1 h 30 de cours par semaine, le lundi.", ResumeEmploiDuTempsClasse.Rediger(creneaux));
    }
}
