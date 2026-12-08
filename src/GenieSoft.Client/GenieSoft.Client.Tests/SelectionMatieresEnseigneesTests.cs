using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Points 7.2 et 7.3 (correctif de fond) de l'audit : une classe a plusieurs matières, chacune
/// avec son enseignant, et un titulaire choisi parmi elles. <see cref="SelectionMatieresEnseignees"/>
/// porte ce choix pour « Nouvelle classe » et « Modifier la classe », et sait l'appliquer
/// (créer, retirer, remplacer des affectations) sans jamais laisser deux titulaires.
/// </summary>
public class SelectionMatieresEnseigneesTests
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly MatiereApiDto Maths = new(Guid.NewGuid(), "Mathématiques", null);
    private static readonly MatiereApiDto Francais = new(Guid.NewGuid(), "Français", null);
    private static readonly MatiereApiDto Anglais = new(Guid.NewGuid(), "Anglais", null);
    private static readonly MatiereApiDto Latin = new(Guid.NewGuid(), "Latin", null, EstSupprime: true);
    private static readonly EnseignantApiDto Halima = new(Guid.NewGuid(), "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null, MatiereIds: [Maths.Id, Francais.Id, Anglais.Id]);
    private static readonly EnseignantApiDto Moussa = new(Guid.NewGuid(), "Moussa", "Abdou", Guid.NewGuid(), true, null, null, null, null, null, MatiereIds: [Maths.Id, Francais.Id, Anglais.Id]);
    private static readonly EnseignantApiDto Parti = new(Guid.NewGuid(), "Idrissa", "Garba", Guid.NewGuid(), false, null, null, null, null, null, MatiereIds: [Maths.Id, Francais.Id, Anglais.Id]);

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public List<CreerAffectationEnseignantApiRequest> Creations { get; } = [];
        public List<Guid> Archivages { get; } = [];
        public HashSet<Guid> MatieresEnEchec { get; } = [];

        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
        {
            if (MatieresEnEchec.Contains(requete.MatiereId)) throw new DomainException("Cette matière est archivée.");
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct)
        {
            Archivages.Add(affectationEnseignantId);
            return Task.CompletedTask;
        }
    }

    private static SelectionMatieresEnseignees Charger(IReadOnlyList<AffectationEnseignantApiDto>? existantes = null)
    {
        var selection = new SelectionMatieresEnseignees();
        selection.Charger([Maths, Francais, Anglais, Latin], [Halima, Moussa, Parti], existantes ?? []);
        return selection;
    }

    private static LigneMatiereEnseignee Ligne(SelectionMatieresEnseignees s, MatiereApiDto m) => s.Lignes.Single(l => l.Matiere.Id == m.Id);

    private static AffectationEnseignantApiDto Existante(MatiereApiDto m, EnseignantApiDto e, bool titulaire = false, decimal? coefficient = null, decimal? heures = null) =>
        new(Guid.NewGuid(), e.Id, IdClasse, m.Id, IdAnnee, coefficient, heures, titulaire);

    private static void Cocher(SelectionMatieresEnseignees s, MatiereApiDto m, EnseignantApiDto? e)
    {
        var ligne = Ligne(s, m);
        ligne.EstCochee = true;
        ligne.Enseignant = e;
    }

    // ---------- Construction ----------

    [Fact]
    public void UneLigneParMatiereNonArchiveeTrieeParNomEtRienNEstCoche()
    {
        var s = Charger();

        Assert.Equal(["Anglais", "Français", "Mathématiques"], s.Lignes.Select(l => l.Matiere.Nom));
        Assert.All(s.Lignes, l => Assert.False(l.EstCochee));
        Assert.Equal("Aucune matière sélectionnée", s.ResumeSelection);
        Assert.Empty(s.TitulairesPossibles);
    }

    [Fact]
    public void LesEnseignantsProposesSontLesEnseignantsActifsQuiOntLaMatiere() // Travail 23 : la fiche enseignant porte la matière
    {
        var s = Charger();

        Assert.All(s.Lignes, l => Assert.Equal([Halima.Id, Moussa.Id], l.Enseignants.Select(e => e.Id)));
    }

    [Fact]
    public void LesAffectationsExistantesPreCochentLesLignesEtDesignentLeTitulaire()
    {
        var s = Charger([Existante(Maths, Halima, titulaire: true), Existante(Francais, Moussa)]);

        Assert.True(Ligne(s, Maths).EstCochee);
        Assert.Equal(Halima, Ligne(s, Maths).Enseignant);
        Assert.True(Ligne(s, Francais).EstCochee);
        Assert.False(Ligne(s, Anglais).EstCochee);
        Assert.Same(Ligne(s, Maths), s.Titulaire);
        Assert.Equal("2 matières sélectionnées", s.ResumeSelection);
    }

    [Fact]
    public void UnEnseignantInactifDejaAffecteResteAffichePourNePasPerdreLAffectation()
    {
        var s = Charger([Existante(Maths, Parti)]);

        var ligne = Ligne(s, Maths);
        Assert.Equal(Parti, ligne.Enseignant);
        Assert.Contains(Parti, ligne.Enseignants);
        Assert.DoesNotContain(Parti, Ligne(s, Francais).Enseignants);
    }

    // ---------- Validation et titulaire ----------

    [Fact]
    public void UneMatiereCocheeSansEnseignantEstRefuseeAvecUnMessageSurLaLigne()
    {
        var s = Charger();
        Cocher(s, Maths, null);

        Assert.False(s.Valider());
        Assert.Equal("Choisissez l'enseignant de cette matière.", Ligne(s, Maths).Erreur);

        Ligne(s, Maths).Enseignant = Halima;
        Assert.Null(Ligne(s, Maths).Erreur);
        Assert.True(s.Valider());
    }

    [Fact]
    public void SeulesLesLignesCompletesPeuventEtreTitulaires()
    {
        var s = Charger();
        Cocher(s, Maths, Halima);
        Cocher(s, Francais, null);

        Assert.Equal([Ligne(s, Maths)], s.TitulairesPossibles);
    }

    [Fact]
    public void DecocherLaMatiereDuTitulaireLaRetireDesTitulaires()
    {
        var s = Charger();
        Cocher(s, Maths, Halima);
        s.Titulaire = Ligne(s, Maths);

        Ligne(s, Maths).EstCochee = false;

        Assert.Null(s.Titulaire);
        Assert.Empty(s.TitulairesPossibles);
    }

    [Fact]
    public void LeResumeSuitLesMatieresCompletes()
    {
        var s = Charger();
        Cocher(s, Maths, Halima);
        Assert.Equal("1 matière sélectionnée", s.ResumeSelection);

        Cocher(s, Francais, Moussa);
        Assert.Equal("2 matières sélectionnées", s.ResumeSelection);
    }

    [Fact]
    public void UneModificationDeLaSelectionEstSignalee()
    {
        var s = Charger();
        var signalements = 0;
        s.SelectionModifiee += (_, _) => signalements++;

        Cocher(s, Maths, Halima);
        s.Titulaire = Ligne(s, Maths);

        Assert.True(signalements >= 3);
    }

    // ---------- Application : nouvelle classe ----------

    [Fact]
    public async Task UneNouvelleClasseCreeUneAffectationParMatiereAvecLeTitulaire()
    {
        var s = Charger();
        var depot = new FakeAffectationRepository();
        Cocher(s, Maths, Halima);
        Cocher(s, Francais, Moussa);
        s.Titulaire = Ligne(s, Maths);

        var echecs = await s.AppliquerAsync(depot, IdClasse, IdAnnee, [], Ct);

        Assert.Empty(echecs);
        Assert.Equal(2, depot.Creations.Count);
        Assert.All(depot.Creations, c => Assert.Equal(IdClasse, c.ClasseId));
        Assert.All(depot.Creations, c => Assert.Equal(IdAnnee, c.AnneeScolaireId));
        Assert.True(depot.Creations.Single(c => c.MatiereId == Maths.Id).ProfesseurPrincipal);
        Assert.Equal(Halima.Id, depot.Creations.Single(c => c.MatiereId == Maths.Id).EnseignantId);
        Assert.False(depot.Creations.Single(c => c.MatiereId == Francais.Id).ProfesseurPrincipal);
        Assert.Empty(depot.Archivages);
    }

    [Fact]
    public async Task UneMatiereEnEchecEstSignaleeSansBloquerLesAutres()
    {
        var s = Charger();
        var depot = new FakeAffectationRepository();
        depot.MatieresEnEchec.Add(Francais.Id);
        Cocher(s, Maths, Halima);
        Cocher(s, Francais, Moussa);

        var echecs = await s.AppliquerAsync(depot, IdClasse, IdAnnee, [], Ct);

        Assert.Equal(Maths.Id, Assert.Single(depot.Creations).MatiereId);
        Assert.Equal("Français : Cette matière est archivée.", Assert.Single(echecs));
    }

    // ---------- Application : modification ----------

    [Fact]
    public async Task SansChangementAucuneAffectationNEstTouchee()
    {
        var existantes = new[] { Existante(Maths, Halima, titulaire: true), Existante(Francais, Moussa) };
        var s = Charger(existantes);
        var depot = new FakeAffectationRepository();

        var echecs = await s.AppliquerAsync(depot, IdClasse, IdAnnee, existantes, Ct);

        Assert.Empty(echecs);
        Assert.Empty(depot.Creations);
        Assert.Empty(depot.Archivages);
    }

    [Fact]
    public async Task ChangerLEnseignantArchiveLAncienneAffectationEtCreeLaNouvelleEnGardantCoefficientEtHeures()
    {
        var ancienne = Existante(Maths, Halima, titulaire: true, coefficient: 3m, heures: 5m);
        var s = Charger([ancienne]);
        var depot = new FakeAffectationRepository();
        Ligne(s, Maths).Enseignant = Moussa;

        var echecs = await s.AppliquerAsync(depot, IdClasse, IdAnnee, [ancienne], Ct);

        Assert.Empty(echecs);
        Assert.Equal(ancienne.Id, Assert.Single(depot.Archivages));
        var creation = Assert.Single(depot.Creations);
        Assert.Equal(Moussa.Id, creation.EnseignantId);
        Assert.Equal(Maths.Id, creation.MatiereId);
        Assert.True(creation.ProfesseurPrincipal);
        Assert.Equal(3m, creation.Coefficient);
        Assert.Equal(5m, creation.HeuresParSemaine);
    }

    [Fact]
    public async Task DecocherUneMatiereArchiveSonAffectation()
    {
        var francais = Existante(Francais, Moussa);
        var s = Charger([francais]);
        var depot = new FakeAffectationRepository();
        Ligne(s, Francais).EstCochee = false;

        await s.AppliquerAsync(depot, IdClasse, IdAnnee, [francais], Ct);

        Assert.Equal(francais.Id, Assert.Single(depot.Archivages));
        Assert.Empty(depot.Creations);
    }

    [Fact]
    public async Task ChangerDeTitulaireNeLaisseJamaisDeuxTitulaires()
    {
        var maths = Existante(Maths, Halima, titulaire: true);
        var francais = Existante(Francais, Moussa);
        var s = Charger([maths, francais]);
        var depot = new FakeAffectationRepository();
        s.Titulaire = Ligne(s, Francais);

        await s.AppliquerAsync(depot, IdClasse, IdAnnee, [maths, francais], Ct);

        // Mathématiques redevient une matière ordinaire, Français devient la matière du titulaire.
        Assert.Equivalent(new[] { maths.Id, francais.Id }, depot.Archivages);
        Assert.Equal(2, depot.Creations.Count);
        Assert.False(depot.Creations.Single(c => c.MatiereId == Maths.Id).ProfesseurPrincipal);
        Assert.True(depot.Creations.Single(c => c.MatiereId == Francais.Id).ProfesseurPrincipal);
    }

    [Fact]
    public async Task UnTitulaireEnDoubleDansLesDonneesEstRamenesAUnSeul()
    {
        // Données héritées du bug du Point 7.3 : deux affectations de titulaire pour la même classe.
        var maths = Existante(Maths, Halima, titulaire: true);
        var ancien = Existante(Latin, Moussa, titulaire: true); // matière archivée : sans ligne
        var s = Charger([maths, ancien]);
        var depot = new FakeAffectationRepository();

        await s.AppliquerAsync(depot, IdClasse, IdAnnee, [maths, ancien], Ct);

        Assert.Equal(ancien.Id, Assert.Single(depot.Archivages));
        Assert.Empty(depot.Creations);
    }

    [Fact]
    public async Task ReessayerApresUnEchecNeDupliqueRien()
    {
        var s = Charger();
        var depot = new FakeAffectationRepository();
        depot.MatieresEnEchec.Add(Francais.Id);
        Cocher(s, Maths, Halima);
        Cocher(s, Francais, Moussa);

        await s.AppliquerAsync(depot, IdClasse, IdAnnee, [], Ct);
        depot.MatieresEnEchec.Clear();
        var echecs = await s.AppliquerAsync(depot, IdClasse, IdAnnee, [], Ct);

        Assert.Empty(echecs);
        Assert.Equal(2, depot.Creations.Count);
        Assert.Single(depot.Creations, c => c.MatiereId == Maths.Id);
        Assert.Single(depot.Creations, c => c.MatiereId == Francais.Id);
    }
}
