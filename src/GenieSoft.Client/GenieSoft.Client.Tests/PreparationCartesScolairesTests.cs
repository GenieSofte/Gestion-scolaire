using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>La préparation des cartes d'une classe ou d'une sélection (RAPPORT.md §127.6-C, lot 3) : pour chaque élève, la carte telle qu'elle
/// sortira, ou la raison claire pour laquelle elle ne peut pas sortir ; le numéro (celui de la carte valable, sinon celui de la prochaine) ; le
/// résumé « 38 cartes prêtes · 3 sans photo · 1 incomplète ».</summary>
public class PreparationCartesScolairesTests
{
    private static readonly AnneeScolaireApiDto Annee = new(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));

    private static ClasseApiDto Classe() => ConstructeurCarteScolaireTests.Classe() with { AnneeScolaireId = Annee.Id };

    private static InscriptionApiDto Inscrire(EleveApiDto eleve, ClasseApiDto classe) =>
        new(Guid.NewGuid(), eleve.Id, Annee.Id, classe.Id, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);

    private static DonneesCartesScolaires Donnees(
        ClasseApiDto classe, IReadOnlyList<CarteScolaireLigne>? cartes = null, Func<EleveApiDto, string?>? photo = null,
        IReadOnlyList<EleveTuteurApiDto>? liens = null, IReadOnlyList<TuteurApiDto>? tuteurs = null) => new(
        [classe], [Annee], ConstructeurCarteScolaireTests.Babari(), liens ?? [], tuteurs ?? [], cartes ?? [], photo ?? (_ => "/photos/eleve.jpg"));

    private static CarteScolaireLigne Ligne(Guid eleveId, int rang, StatutCarteScolaire statut, string matricule = "CSB-0142") => new(
        Guid.NewGuid(), eleveId, Annee.Id, rang, $"{matricule} · 26 · {rang}", statut, DateTime.UtcNow, null, null,
        statut == StatutCarteScolaire.Valable ? null : DateTime.UtcNow);

    [Fact]
    public void Un_eleve_inscrit_et_complet_a_sa_carte_prete_sous_le_numero_de_sa_premiere_carte()
    {
        var classe = Classe();
        var eleve = ConstructeurCarteScolaireTests.Aichatou();

        var carte = Assert.Single(PreparationCartesScolaires.Preparer([new(eleve, Inscrire(eleve, classe))], Donnees(classe)));

        Assert.Equal(EtatCartePreparee.Prete, carte.Etat);
        Assert.Equal("Prête", carte.LibelleEtat);
        Assert.True(carte.EstExportable);
        Assert.Equal("CSB-0142 · 26 · 1", carte.Numero);
        Assert.Null(carte.CarteValable);
        Assert.Equal("Nouvelle carte : n° CSB-0142 · 26 · 1", carte.TexteNumero);
        Assert.Equal("N° CSB-0142 · 26 · 1", carte.Document!.Numero);
        Assert.Equal("Aïchatou MAHAMADOU IBRAHIM", carte.NomEleve);
        Assert.Equal("4e B", carte.Classe);
        Assert.Equal(Annee.Id, carte.AnneeScolaireId);
    }

    [Fact]
    public void Un_eleve_qui_a_deja_une_carte_valable_garde_son_numero()
    {
        var classe = Classe();
        var eleve = ConstructeurCarteScolaireTests.Aichatou();
        var cartes = new List<CarteScolaireLigne> { Ligne(eleve.Id, 1, StatutCarteScolaire.Remplacee), Ligne(eleve.Id, 2, StatutCarteScolaire.Valable) };

        var carte = Assert.Single(PreparationCartesScolaires.Preparer([new(eleve, Inscrire(eleve, classe))], Donnees(classe, cartes)));

        Assert.Equal("CSB-0142 · 26 · 2", carte.Numero);
        Assert.Equal(cartes[1].Id, carte.CarteValable!.Id);
        Assert.Equal("Carte n° CSB-0142 · 26 · 2", carte.TexteNumero);
    }

    [Fact]
    public void Apres_une_carte_perdue_la_suivante_prend_le_rang_suivant_et_la_carte_d_un_autre_eleve_ne_compte_pas()
    {
        var classe = Classe();
        var eleve = ConstructeurCarteScolaireTests.Aichatou();
        var cartes = new List<CarteScolaireLigne>
        {
            Ligne(eleve.Id, 1, StatutCarteScolaire.Perdue),
            Ligne(Guid.NewGuid(), 3, StatutCarteScolaire.Valable, "CSB-0200"),
        };

        var carte = Assert.Single(PreparationCartesScolaires.Preparer([new(eleve, Inscrire(eleve, classe))], Donnees(classe, cartes)));

        Assert.Equal("CSB-0142 · 26 · 2", carte.Numero);
        Assert.Null(carte.CarteValable);
    }

    [Fact]
    public void Un_eleve_sans_photo_sort_avec_un_cadre_vide()
    {
        var classe = Classe();
        var eleve = ConstructeurCarteScolaireTests.Aichatou();

        var carte = Assert.Single(PreparationCartesScolaires.Preparer([new(eleve, Inscrire(eleve, classe))], Donnees(classe, photo: _ => null)));

        Assert.Equal(EtatCartePreparee.SansPhoto, carte.Etat);
        Assert.Equal("Sans photo", carte.LibelleEtat);
        Assert.True(carte.EstExportable);
        Assert.False(carte.Document!.AUnePhoto);
    }

    [Fact]
    public void Une_donnee_manquante_rend_la_carte_incomplete_avec_la_raison()
    {
        var classe = Classe();
        var eleve = ConstructeurCarteScolaireTests.Aichatou() with { DateNaissance = default };

        var carte = Assert.Single(PreparationCartesScolaires.Preparer([new(eleve, Inscrire(eleve, classe))], Donnees(classe)));

        Assert.Equal(EtatCartePreparee.Incomplete, carte.Etat);
        Assert.Equal("Incomplète", carte.LibelleEtat);
        Assert.False(carte.EstExportable);
        Assert.Null(carte.Document);
        Assert.Contains("date de naissance", carte.Motif, StringComparison.OrdinalIgnoreCase);
        Assert.False(carte.RefusParametres);
    }

    [Fact]
    public void Un_eleve_sans_inscription_n_a_pas_de_carte()
    {
        var classe = Classe();
        var eleve = ConstructeurCarteScolaireTests.Aichatou();

        var carte = Assert.Single(PreparationCartesScolaires.Preparer([new(eleve, null)], Donnees(classe)));

        Assert.Equal(EtatCartePreparee.NonInscrit, carte.Etat);
        Assert.Equal("Non inscrite", carte.LibelleEtat);
        Assert.False(carte.EstExportable);
        Assert.Equal("Aïchatou MAHAMADOU IBRAHIM n'est inscrite dans aucune classe : sa carte ne peut pas être établie. Inscrivez d'abord l'élève.",
            carte.Motif);
    }

    [Fact]
    public void Les_mentions_officielles_absentes_renvoient_vers_les_parametres()
    {
        var classe = Classe();
        var eleve = ConstructeurCarteScolaireTests.Aichatou();
        var donnees = Donnees(classe) with { Etablissement = ConstructeurCarteScolaireTests.Babari(intitule: null) };

        var carte = Assert.Single(PreparationCartesScolaires.Preparer([new(eleve, Inscrire(eleve, classe))], donnees));

        Assert.Equal(EtatCartePreparee.Incomplete, carte.Etat);
        Assert.True(carte.RefusParametres);
    }

    [Fact]
    public void Le_contact_d_urgence_est_le_premier_tuteur_designe()
    {
        var classe = Classe();
        var eleve = ConstructeurCarteScolaireTests.Aichatou();
        var pere = new TuteurApiDto(Guid.NewGuid(), "Ibrahim", "Mahamadou", "Père", "96 00 00 01", null, true);
        var mere = new TuteurApiDto(Guid.NewGuid(), "Zeinabou", "Ali", "Mère", "96 11 46 36", null, false);
        var liens = new List<EleveTuteurApiDto>
        {
            new(Guid.NewGuid(), eleve.Id, pere.Id, false, 1),
            new(Guid.NewGuid(), eleve.Id, mere.Id, true, 2),
        };

        var carte = Assert.Single(PreparationCartesScolaires.Preparer(
            [new(eleve, Inscrire(eleve, classe))], Donnees(classe, liens: liens, tuteurs: [pere, mere])));

        Assert.Equal("96 11 46 36", PreparationCartesScolaires.TelephoneUrgence(eleve.Id, liens, [pere, mere]));
        Assert.Contains(carte.Document!.Lignes.SelectMany(l => new[] { l.Premier, l.Second }), c => c?.Etiquette == "Contact d'urgence");
    }

    [Fact]
    public void Le_resume_compte_les_cartes_pretes_sans_photo_et_incompletes()
    {
        var classe = Classe();
        var prete = ConstructeurCarteScolaireTests.Aichatou(matricule: "CSB-0001");
        var sansPhoto = ConstructeurCarteScolaireTests.Aichatou(matricule: "CSB-0002");
        var incomplete = ConstructeurCarteScolaireTests.Aichatou(matricule: "CSB-0003") with { DateNaissance = default };
        var nonInscrit = ConstructeurCarteScolaireTests.Aichatou(matricule: "CSB-0004");

        var cartes = PreparationCartesScolaires.Preparer(
            [new(prete, Inscrire(prete, classe)), new(sansPhoto, Inscrire(sansPhoto, classe)), new(incomplete, Inscrire(incomplete, classe)),
             new(nonInscrit, null)],
            Donnees(classe, photo: e => e.Id == sansPhoto.Id ? null : "/photos/eleve.jpg"));

        Assert.Equal("1 carte prête · 1 sans photo · 2 incomplètes", PreparationCartesScolaires.Resume(cartes));
        Assert.Equal("Aucun élève", PreparationCartesScolaires.Resume([]));
    }

    [Fact]
    public void Les_eleves_sont_ranges_par_nom_puis_prenoms()
    {
        var classe = Classe();
        var zara = ConstructeurCarteScolaireTests.Aichatou(nom: "Abdou", prenom: "Zara", matricule: "CSB-0001");
        var adam = ConstructeurCarteScolaireTests.Aichatou(nom: "Abdou", prenom: "Adam", matricule: "CSB-0002");
        var bachir = ConstructeurCarteScolaireTests.Aichatou(nom: "Alio", prenom: "Bachir", matricule: "CSB-0003");

        var cartes = PreparationCartesScolaires.Preparer(
            [new(bachir, Inscrire(bachir, classe)), new(zara, Inscrire(zara, classe)), new(adam, Inscrire(adam, classe))], Donnees(classe));

        Assert.Equal(["Adam ABDOU", "Zara ABDOU", "Bachir ALIO"], cartes.Select(c => c.NomEleve));
    }
}
