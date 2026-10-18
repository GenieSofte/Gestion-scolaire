using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>États d'une section de la Fiche Élève (RAPPORT.md §106) : chargement, vide, données, erreur SANS détail technique, « Réessayer », résultats obsolètes ignorés.</summary>
public class SectionFicheTests
{
    private static SectionFiche<List<string>> Creer(Func<Task<List<string>>> lecture, Func<string>? messageErreur = null) =>
        new(_ => lecture(), () => "Rien à montrer.", messageErreur ?? (() => "La section n'a pas pu être chargée."), l => l.Count == 0);

    [Fact]
    public void Une_section_neuve_est_en_chargement_jamais_vide()
    {
        var section = Creer(() => Task.FromResult(new List<string>()));

        Assert.Equal(EtatSection.Chargement, section.Etat);
        Assert.True(section.EstChargement);
        Assert.False(section.EstVide);
        Assert.True(section.JamaisChargee);
    }

    [Fact]
    public async Task Des_donnees_donnent_l_etat_Donnees()
    {
        var section = Creer(() => Task.FromResult(new List<string> { "a" }));

        await section.ChargerAsync();

        Assert.True(section.ADonnees);
        Assert.Equal(["a"], section.Donnees);
        Assert.False(section.JamaisChargee);
    }

    [Fact]
    public async Task Aucune_donnee_donne_l_etat_Vide_avec_son_message()
    {
        var section = Creer(() => Task.FromResult(new List<string>()));

        await section.ChargerAsync();

        Assert.True(section.EstVide);
        Assert.Equal("Rien à montrer.", section.MessageVide);
        Assert.False(section.AErreur);
    }

    [Fact]
    public async Task Une_exception_donne_l_etat_Erreur_et_jamais_son_texte()
    {
        var section = Creer(() => throw new InvalidOperationException("SQLite Error 11: database disk image is malformed"));

        await section.ChargerAsync();

        Assert.True(section.AErreur);
        Assert.False(section.EstVide);
        Assert.Equal("La section n'a pas pu être chargée.", section.MessageErreur);
        Assert.DoesNotContain("SQLite", section.MessageErreur);
        Assert.Null(section.Donnees);
    }

    [Fact]
    public async Task Reessayer_est_possible_apres_une_erreur_et_efface_le_message()
    {
        var appels = 0;
        var section = Creer(() => ++appels == 1 ? throw new InvalidOperationException("panne") : Task.FromResult(new List<string> { "ok" }));

        await section.ChargerAsync();
        Assert.True(section.ReessayerCommand.CanExecute(null));
        await section.ReessayerCommand.ExecuteAsync(null);

        Assert.True(section.ADonnees);
        Assert.Null(section.MessageErreur);
        Assert.Equal(2, appels);
    }

    [Fact]
    public async Task Pendant_le_chargement_reessayer_n_est_pas_proposable()
    {
        var attente = new TaskCompletionSource<List<string>>();
        var section = Creer(() => attente.Task);

        var chargement = section.ChargerAsync();
        Assert.False(section.ReessayerCommand.CanExecute(null));

        attente.SetResult(["x"]);
        await chargement;
        Assert.True(section.ReessayerCommand.CanExecute(null));
    }

    [Fact]
    public async Task Un_resultat_obsolete_n_ecrase_pas_une_lecture_plus_recente()
    {
        var premiere = new TaskCompletionSource<List<string>>();
        var appels = 0;
        var section = Creer(() => ++appels == 1 ? premiere.Task : Task.FromResult(new List<string> { "recent" }));

        var lecture1 = section.ChargerAsync();
        await section.ChargerAsync(); // lecture plus récente, terminée la première
        premiere.SetResult(["obsolete"]);
        await lecture1;

        Assert.Equal(["recent"], section.Donnees);
    }

    [Fact]
    public async Task Le_chargement_paresseux_ne_lit_qu_une_fois_puis_invalider_permet_de_relire()
    {
        var appels = 0;
        var section = Creer(() =>
        {
            appels++;
            return Task.FromResult(new List<string> { "a" });
        });

        await section.AssurerChargementAsync();
        await section.AssurerChargementAsync();
        Assert.Equal(1, appels);

        section.Invalider();
        Assert.True(section.JamaisChargee);
        await section.AssurerChargementAsync();
        Assert.Equal(2, appels);
    }

    [Fact]
    public async Task Le_message_d_erreur_est_evalue_au_moment_de_l_echec()
    {
        var nom = "Awa";
        var section = Creer(() => throw new InvalidOperationException(), () => $"Les notes de {nom} n'ont pas pu être chargées.");
        nom = "Fatouma"; // le nom a changé (modification du dossier) avant l'échec

        await section.ChargerAsync();

        Assert.Equal("Les notes de Fatouma n'ont pas pu être chargées.", section.MessageErreur);
    }

    [Fact]
    public void Definir_et_Echouer_remplacent_l_etat_sans_lecture()
    {
        var section = Creer(() => Task.FromResult(new List<string>()));

        section.Definir(["derive"]);
        Assert.True(section.ADonnees);

        section.Echouer();
        Assert.True(section.AErreur);
        Assert.Equal("La section n'a pas pu être chargée.", section.MessageErreur);
    }

    [Fact]
    public async Task Les_changements_d_etat_sont_notifies_a_l_ecran()
    {
        var section = Creer(() => Task.FromResult(new List<string> { "a" }));
        var notifies = new List<string?>();
        section.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);

        await section.ChargerAsync();

        Assert.Contains(nameof(ISectionFiche.ADonnees), notifies);
        Assert.Contains(nameof(ISectionFiche.EstChargement), notifies);
        Assert.Contains("Donnees", notifies);
    }
}
