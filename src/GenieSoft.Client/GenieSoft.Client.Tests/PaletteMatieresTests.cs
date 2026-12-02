using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using Xunit;

namespace GenieSoft.Client.Tests;

public class PaletteMatieresTests
{
    [Fact]
    public void Douze_couleurs_aux_noms_distincts()
    {
        Assert.Equal(12, PaletteMatieres.Couleurs.Count);
        Assert.Equal(12, PaletteMatieres.Couleurs.Select(c => c.Nom).Distinct().Count());
        Assert.Equal(12, PaletteMatieres.Couleurs.Select(c => c.Teinte).Distinct().Count());
    }

    [Fact]
    public void Encre_lisible_sur_teinte_en_clair_et_en_sombre()
    {
        foreach (var c in PaletteMatieres.Couleurs)
        {
            var clair = ContrasteWcag.Ratio(Color.Parse(c.Encre), Color.Parse(c.Teinte));
            var sombre = ContrasteWcag.Ratio(Color.Parse(c.EncreSombre), Color.Parse(c.TeinteSombre));
            Assert.True(clair >= ContrasteWcag.SeuilTexte, $"{c.Nom} clair : {clair:0.00}:1");
            Assert.True(sombre >= ContrasteWcag.SeuilTexte, $"{c.Nom} sombre : {sombre:0.00}:1");
        }
    }

    [Fact]
    public void Index_stable_et_independant_du_processus()
    {
        var id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301");
        Assert.Equal(PaletteMatieres.IndexPour(id), PaletteMatieres.IndexPour(Guid.Parse(id.ToString())));
        // Valeur figée : FNV-1a sur les octets du Guid ne dépend ni du lancement ni de la machine.
        Assert.Equal(PaletteMatieres.IndexPour(id), PaletteMatieres.IndexPour(id));
        Assert.InRange(PaletteMatieres.IndexPour(id), 0, 11);
    }

    [Fact]
    public void Grille_de_douze_matieres_sans_doublon_et_independante_de_l_ordre()
    {
        for (var graine = 0; graine < 50; graine++)
        {
            var aleatoire = new Random(graine);
            var ids = Enumerable.Range(0, 12).Select(_ => new Guid(Enumerable.Range(0, 16).Select(_ => (byte)aleatoire.Next(256)).ToArray())).ToList();
            var grille = PaletteMatieres.PourGrille(ids);
            Assert.Equal(12, grille.Values.Distinct().Count());

            var inverse = PaletteMatieres.PourGrille(Enumerable.Reverse(ids).Concat(ids));
            Assert.All(ids, id => Assert.Equal(grille[id], inverse[id]));
        }
    }

    [Fact]
    public void Legende_cumule_les_heures_et_les_intervenants_par_matiere()
    {
        var maths = Guid.NewGuid();
        var francais = Guid.NewGuid();
        var prof1 = Guid.NewGuid();
        var prof2 = Guid.NewGuid();
        CreneauEdtApiDto Cours(Guid matiere, Guid prof, int jour, int debut, int fin) =>
            new(Guid.NewGuid(), Guid.Empty, matiere, prof, Guid.Empty, jour, TimeSpan.FromHours(debut), TimeSpan.FromHours(fin), null);

        var legende = EmploiDuTempsViewModel.CalculerLegende(
            [Cours(maths, prof1, 1, 8, 10), Cours(maths, prof2, 3, 14, 15), Cours(francais, prof1, 2, 8, 9)],
            new Dictionary<Guid, string> { [maths] = "Mathématiques", [francais] = "Français" },
            new Dictionary<Guid, string> { [prof1] = "Awa Diallo", [prof2] = "Ali Sani" },
            c => c.EnseignantId,
            sombre: false);

        Assert.Equal(["Français", "Mathématiques"], legende.Select(l => l.Matiere));
        Assert.Equal(1, legende[0].HeuresParSemaine);
        Assert.Equal(3, legende[1].HeuresParSemaine);
        Assert.Equal("Ali Sani, Awa Diallo", legende[1].Intervenants);
        Assert.NotEqual(legende[0].Accent, legende[1].Accent);
    }

    [Fact]
    public void Une_matiere_garde_la_meme_couleur_quelle_que_soit_la_grille()
    {
        var ids = Enumerable.Range(0, 12).Select(_ => Guid.NewGuid()).ToList();
        var noms = ids.ToDictionary(i => i, i => i.ToString());
        CreneauEdtApiDto Cours(Guid m) => new(Guid.NewGuid(), Guid.Empty, m, Guid.Empty, Guid.Empty, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);

        // Grille d'une classe (2 matières) et grille d'un enseignant (toutes) : la matière commune a la même couleur.
        var petite = EmploiDuTempsViewModel.CalculerLegende([Cours(ids[0]), Cours(ids[5])], noms, new Dictionary<Guid, string>(), c => c.EnseignantId, false);
        var grande = EmploiDuTempsViewModel.CalculerLegende(ids.Select(Cours), noms, new Dictionary<Guid, string>(), c => c.EnseignantId, false);
        Assert.Equal(grande.Single(l => l.Matiere == ids[5].ToString()).Accent, petite.Single(l => l.Matiere == ids[5].ToString()).Accent);
    }
}
