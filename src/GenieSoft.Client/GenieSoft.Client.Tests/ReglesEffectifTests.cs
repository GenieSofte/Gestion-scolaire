using System;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>La règle de comptage partagée par Tableau de bord, Statistiques et Classes : un faux chiffre ici est faux partout.</summary>
public sealed class ReglesEffectifTests
{
    private static readonly Guid Annee = Guid.NewGuid();
    private static readonly Guid AutreAnnee = Guid.NewGuid();

    private static EleveApiDto Eleve(bool actif = true) => new(Guid.NewGuid(), "M", "P", "N", Guid.NewGuid(), actif);

    private static ClasseApiDto Classe(Guid annee, bool supprimee = false) =>
        new(Guid.NewGuid(), "6ème A", Guid.NewGuid(), null, annee, 40, CycleApi.College, TypeEnseignementApi.General, null, supprimee);

    private static InscriptionApiDto Inscription(EleveApiDto e, ClasseApiDto c, DateTime? le = null) =>
        new(Guid.NewGuid(), e.Id, c.AnneeScolaireId, c.Id, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive, le);

    [Fact]
    public void Ne_compte_ni_les_eleves_inactifs_ni_les_classes_supprimees_ni_les_autres_annees()
    {
        var classe = Classe(Annee);
        var supprimee = Classe(Annee, supprimee: true);
        var ancienne = Classe(AutreAnnee);
        var present = Eleve();
        var archive = Eleve(actif: false);
        var dansSupprimee = Eleve();
        var anneePassee = Eleve();

        var inscrits = ReglesEffectif.Inscrits(
            [present, archive, dansSupprimee, anneePassee], [classe, supprimee, ancienne],
            [Inscription(present, classe), Inscription(archive, classe), Inscription(dansSupprimee, supprimee), Inscription(anneePassee, ancienne)],
            Annee);

        Assert.Equal(present.Id, Assert.Single(inscrits).Eleve.Id);
    }

    [Fact]
    public void Un_eleve_inscrit_deux_fois_compte_une_fois_dans_sa_classe_la_plus_recente()
    {
        var avant = Classe(Annee);
        var apres = Classe(Annee);
        var eleve = Eleve();
        InscriptionApiDto[] inscriptions = [Inscription(eleve, avant, new DateTime(2026, 9, 1)), Inscription(eleve, apres, new DateTime(2026, 10, 1))];

        Assert.Equal(apres.Id, Assert.Single(ReglesEffectif.Inscrits([eleve], [avant, apres], inscriptions, Annee)).Classe.Id);
        var parClasse = ReglesEffectif.ParClasse([eleve], [avant, apres], inscriptions);
        Assert.Equal(1, parClasse[apres.Id]);
        Assert.False(parClasse.ContainsKey(avant.Id));
    }

    [Fact]
    public void L_annee_en_cours_est_celle_d_aujourd_hui_pas_la_plus_recente_creee()
    {
        var enCours = new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 6, 30));
        var preparee = new AnneeScolaireApiDto(Guid.NewGuid(), "2027-2028", new DateTime(2027, 9, 1), new DateTime(2028, 6, 30));

        Assert.Equal(enCours, ReglesEffectif.AnneeEnCours([preparee, enCours], new DateTime(2026, 11, 20)));
        Assert.Equal(enCours, ReglesEffectif.AnneeEnCours([preparee, enCours], new DateTime(2027, 7, 15)));
        Assert.Equal(preparee, ReglesEffectif.AnneeEnCours([preparee], new DateTime(2026, 11, 20)));
    }
}
