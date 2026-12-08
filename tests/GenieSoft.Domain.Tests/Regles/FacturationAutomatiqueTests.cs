using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Finances, Travail 2a : facturation automatique par niveau, sans doublon.</summary>
public class FacturationAutomatiqueTests
{
    private static readonly Guid Ecole = Guid.NewGuid();
    private static readonly Guid Annee = Guid.NewGuid();
    private static readonly Guid Niveau6e = Guid.NewGuid();
    private static readonly Guid Trimestre1 = Guid.NewGuid();
    private static readonly Guid Trimestre2 = Guid.NewGuid();
    private readonly Guid _eleve = Guid.NewGuid();
    private readonly Classe _classe = new(Ecole, "6e A", Niveau6e, Annee, Cycle.College, TypeEnseignement.General);
    private readonly TypeFrais _scolarite = new("Scolarité", null, obligatoire: true, recurrent: true, null, false, Ecole);
    private readonly TypeFrais _inscription = new("Inscription", null, obligatoire: true, recurrent: false, null, false, Ecole);
    private readonly TypeFrais _cantine = new("Cantine", null, obligatoire: false, recurrent: true, null, false, Ecole);

    private static GrilleTarifaire Tarif(TypeFrais t, Guid periode, decimal montant, Guid? niveau = null) =>
        new(Ecole, t.Id, periode, Secteur.Prive, TypeEnseignement.General, montant, niveau ?? Niveau6e);

    private IReadOnlyList<Echeancier> Facturer(IEnumerable<GrilleTarifaire> grilles, IEnumerable<Echeancier>? existants = null,
        IEnumerable<ClasseExclueFrais>? exclusions = null, IEnumerable<EcheanceFrais>? echeances = null) =>
        FacturationAutomatique.FraisManquants(Ecole, _eleve, _classe, Secteur.Prive, Annee,
            [_scolarite, _inscription, _cantine], grilles, exclusions ?? [], echeances ?? [], existants ?? []);

    [Fact]
    public void Applique_les_obligatoires_du_niveau_et_jamais_les_facultatifs()
    {
        var frais = Facturer([Tarif(_scolarite, Trimestre1, 75_000m), Tarif(_scolarite, Trimestre2, 75_000m), Tarif(_cantine, Trimestre1, 20_000m)]);
        Assert.Equal(2, frais.Count);
        Assert.All(frais, f => Assert.Equal(_scolarite.Id, f.TypeFraisId));
        Assert.Equal(150_000m, FacturationAutomatique.Total(frais));
    }

    [Fact]
    public void Un_niveau_sans_tarif_ou_un_autre_niveau_ne_facture_rien()
    {
        Assert.Empty(Facturer([Tarif(_scolarite, Trimestre1, 75_000m, niveau: Guid.NewGuid())]));
        Assert.Empty(Facturer([]));
    }

    [Fact]
    public void Travail23_une_classe_est_concernee_par_un_frais_seulement_avec_un_tarif_de_son_niveau_et_sans_exclusion()
    {
        var tarifCantine = Tarif(_cantine, Trimestre1, 20_000m);

        Assert.True(FacturationAutomatique.ClasseConcernee(_classe, Secteur.Prive, _cantine.Id, [tarifCantine], []));
        Assert.False(FacturationAutomatique.ClasseConcernee(_classe, Secteur.Prive, _cantine.Id, [Tarif(_cantine, Trimestre1, 20_000m, niveau: Guid.NewGuid())], []));
        Assert.False(FacturationAutomatique.ClasseConcernee(_classe, Secteur.Public, _cantine.Id, [tarifCantine], []));
        Assert.False(FacturationAutomatique.ClasseConcernee(_classe, Secteur.Prive, _cantine.Id, [tarifCantine], [new ClasseExclueFrais(Ecole, _cantine.Id, _classe.Id)]));
    }

    [Fact]
    public void Une_classe_exclue_ne_recoit_pas_le_frais()
    {
        var exclusion = new ClasseExclueFrais(Ecole, _scolarite.Id, _classe.Id);
        Assert.Empty(Facturer([Tarif(_scolarite, Trimestre1, 75_000m)], exclusions: [exclusion]));
    }

    [Fact]
    public void Deux_postes_fabriquent_le_meme_frais()
    {
        var grilles = new[] { Tarif(_scolarite, Trimestre1, 75_000m), Tarif(_inscription, Trimestre1, 10_000m), Tarif(_inscription, Trimestre2, 10_000m) };
        var posteA = Facturer(grilles);
        var posteB = Facturer(grilles);
        Assert.Equal(posteA.Select(f => f.Id).OrderBy(i => i), posteB.Select(f => f.Id).OrderBy(i => i));
        Assert.Single(posteA, f => f.TypeFraisId == _inscription.Id); // payé une fois par an : une seule période
    }

    [Fact]
    public void Un_frais_deja_present_meme_assigne_a_la_main_ou_annule_n_est_jamais_refacture()
    {
        var grilles = new[] { Tarif(_scolarite, Trimestre1, 75_000m), Tarif(_scolarite, Trimestre2, 75_000m) };
        var manuel = new Echeancier(Ecole, _eleve, _scolarite.Id, Trimestre1, Annee, 70_000m, null, id: Guid.NewGuid());
        var annule = new Echeancier(Ecole, _eleve, _scolarite.Id, Trimestre2, Annee, 75_000m, null);
        annule.Annuler("Départ", null, DateTime.UtcNow);
        Assert.Empty(Facturer(grilles, existants: [manuel, annule]));
    }

    [Fact]
    public void La_date_limite_de_la_periode_est_copiee()
    {
        var annee = new AnneeScolaire(Ecole, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 31));
        var classe = new Classe(Ecole, "6e B", Niveau6e, annee.Id, Cycle.College, TypeEnseignement.General);
        var limite = new EcheanceFrais(Ecole, _scolarite.Id, Trimestre1, annee, new DateTime(2026, 10, 15));
        var frais = FacturationAutomatique.FraisManquants(Ecole, _eleve, classe, Secteur.Prive, annee.Id,
            [_scolarite], [Tarif(_scolarite, Trimestre1, 75_000m)], [], [limite], []);
        Assert.Equal(new DateTime(2026, 10, 15), Assert.Single(frais).Echeance!.Value.Date);
    }

    [Fact]
    public void Un_obligatoire_garde_au_moins_un_tarif()
    {
        Assert.NotNull(FacturationAutomatique.MotifObligatoireSansTarif(_scolarite, []));
        Assert.Null(FacturationAutomatique.MotifObligatoireSansTarif(_scolarite, [Tarif(_scolarite, Trimestre1, 1_000m)]));
        Assert.Null(FacturationAutomatique.MotifObligatoireSansTarif(_cantine, []));
    }

    [Theory]
    [InlineData(1, true, false)]
    [InlineData(30, true, false)]
    [InlineData(31, true, true)]
    [InlineData(0, false, false)]
    public void Retard_puis_impaye_apres_30_jours(int joursDepasses, bool enRetard, bool impaye)
    {
        var limite = new DateTime(2026, 10, 1);
        var aujourdHui = limite.AddDays(joursDepasses);
        Assert.Equal(enRetard, SituationPaiement.EstEnRetard(1_000m, limite, aujourdHui));
        Assert.Equal(impaye, SituationPaiement.EstImpaye(1_000m, limite, aujourdHui));
        Assert.False(SituationPaiement.EstImpaye(0m, limite, aujourdHui.AddDays(100)));
    }
}
