using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Portails;
using Xunit;

namespace GenieSoft.Client.Tests;

public class CalculsPortailTests
{
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly Guid AutreEleveId = Guid.NewGuid();
    private static readonly Guid AnneeScolaireId = Guid.NewGuid();
    private static readonly Guid ClasseId = Guid.NewGuid();
    private static readonly Guid EvaluationId = Guid.NewGuid();
    private static readonly Guid MatiereId = Guid.NewGuid();
    private static readonly Guid EcheancierId = Guid.NewGuid();

    [Fact]
    public void ResoudreClasseAfficheeRenvoieLeNomDeLaClasseDeLaDerniereInscription()
    {
        var inscriptions = new[]
        {
            new InscriptionApiDto(Guid.NewGuid(), EleveId, AnneeScolaireId, ClasseId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        };
        var classes = new[]
        {
            new ClasseApiDto(ClasseId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7"),
        };

        Assert.Equal("3ème A", CalculsPortail.ResoudreClasseAffichee(inscriptions, classes, EleveId));
    }

    [Fact]
    public void ResoudreClasseAfficheeRenvoieTiretSiAucuneInscription()
    {
        Assert.Equal("—", CalculsPortail.ResoudreClasseAffichee([], [], EleveId));
    }

    [Fact]
    public void ConstruireNotesJointNotesEvaluationEtMatiere()
    {
        var evaluations = new[]
        {
            new EvaluationApiDto(EvaluationId, Guid.NewGuid(), ClasseId, MatiereId, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.Today, 20, 4, StatutEvaluationApi.Validee),
        };
        var matieres = new[] { new MatiereApiDto(MatiereId, "Mathématiques", null) };
        var notes = new[]
        {
            new NoteApiDto(Guid.NewGuid(), EvaluationId, EleveId, 14, false),
            // Note d'un autre élève — doit être filtrée.
            new NoteApiDto(Guid.NewGuid(), EvaluationId, AutreEleveId, 8, false),
        };

        var lignes = CalculsPortail.ConstruireNotes(notes, evaluations, matieres, EleveId);

        var ligne = Assert.Single(lignes);
        Assert.Equal("Mathématiques", ligne.Matiere);
        Assert.Equal("4", ligne.Coefficient);
        Assert.Equal("14", ligne.Note);
        Assert.Equal("", ligne.Appreciation);
    }

    [Fact]
    public void ConstruireNotesAfficheAbsentPourUneNoteMarqueeAbsente()
    {
        var evaluations = new[]
        {
            new EvaluationApiDto(EvaluationId, Guid.NewGuid(), ClasseId, MatiereId, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.Today, 20, 4, StatutEvaluationApi.Validee),
        };
        var matieres = new[] { new MatiereApiDto(MatiereId, "Mathématiques", null) };
        var notes = new[] { new NoteApiDto(Guid.NewGuid(), EvaluationId, EleveId, null, true) };

        var lignes = CalculsPortail.ConstruireNotes(notes, evaluations, matieres, EleveId);

        Assert.Equal("Absent", Assert.Single(lignes).Note);
    }

    [Fact]
    public void ConstruireNotesIgnoreUneNoteDontLEvaluationEstIntrouvable()
    {
        var notes = new[] { new NoteApiDto(Guid.NewGuid(), Guid.NewGuid(), EleveId, 14, false) };

        Assert.Empty(CalculsPortail.ConstruireNotes(notes, [], [], EleveId));
    }

    [Fact]
    public void CompterAbsencesEnAttenteNeCompteQueCellesDeCetEleveEnAttente()
    {
        var presences = new[]
        {
            new PresenceApiDto(Guid.NewGuid(), EleveId, ClasseId, DateTime.Today, StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
            new PresenceApiDto(Guid.NewGuid(), EleveId, ClasseId, DateTime.Today, StatutPresenceApi.Absent, null, StatutJustificationApi.Justifiee, null),
            new PresenceApiDto(Guid.NewGuid(), AutreEleveId, ClasseId, DateTime.Today, StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
        };

        Assert.Equal(1, CalculsPortail.CompterAbsencesEnAttente(presences, EleveId));
    }

    [Fact]
    public void ConstruireVersementsMarqueRegleQuandLeSoldeEstNul()
    {
        var echeanciers = new[]
        {
            new EcheancierApiDto(EcheancierId, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 8, 20), 60_000m, 0m, StatutEcheancierApi.Solde),
        };
        var paiements = new[]
        {
            new PaiementApiDto(Guid.NewGuid(), EleveId, EcheancierId, 60_000m, new DateTime(2026, 8, 20), Guid.NewGuid(), null, Guid.NewGuid(), null),
        };

        var ligne = Assert.Single(CalculsPortail.ConstruireVersements(echeanciers, paiements, EleveId));

        Assert.Equal("Versement 1 sur 1", ligne.Versement);
        Assert.Equal("60 000 FCFA", ligne.Montant);
        Assert.Equal("Réglé le 20 août 2026", ligne.StatutTexte);
        Assert.True(ligne.AvecRecu);
        Assert.False(ligne.AVenir);
        Assert.Null(ligne.Echeance);
    }

    [Fact]
    public void ConstruireVersementsMarqueAVenirQuandLeSoldeEstPositif()
    {
        var echeanciers = new[]
        {
            new EcheancierApiDto(EcheancierId, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 12, 15), 0m, 60_000m, StatutEcheancierApi.Actif),
        };

        var ligne = Assert.Single(CalculsPortail.ConstruireVersements(echeanciers, [], EleveId));

        Assert.Equal("", ligne.StatutTexte);
        Assert.False(ligne.AvecRecu);
        Assert.True(ligne.AVenir);
        Assert.Equal("échéance 15 déc. 2026", ligne.Echeance);
    }

    [Fact]
    public void ConstruireVersementsNumeroteParOrdreDEcheanceCroissante()
    {
        var echeancier2Id = Guid.NewGuid();
        var echeanciers = new[]
        {
            new EcheancierApiDto(echeancier2Id, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 12, 15), 0m, 60_000m, StatutEcheancierApi.Actif),
            new EcheancierApiDto(EcheancierId, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 8, 20), 60_000m, 0m, StatutEcheancierApi.Solde),
        };

        var lignes = CalculsPortail.ConstruireVersements(echeanciers, [], EleveId);

        Assert.Equal(2, lignes.Count);
        Assert.Equal("Versement 1 sur 2", lignes[0].Versement);
        Assert.Equal("Versement 2 sur 2", lignes[1].Versement);
    }

    [Fact]
    public void ResoudrePremierTuteurAfficheRenvoieLePremierTuteurLie()
    {
        var tuteurId = Guid.NewGuid();
        var liens = new[] { new EleveTuteurApiDto(Guid.NewGuid(), EleveId, tuteurId, true, 1) };
        var tuteurs = new[] { new TuteurApiDto(tuteurId, "Ibrahim", "Souleymane", "Père", "90000000", null, true) };

        Assert.Equal("Tuteur : Ibrahim Souleymane", CalculsPortail.ResoudrePremierTuteurAffiche(liens, tuteurs, EleveId));
    }

    [Fact]
    public void ResoudrePremierTuteurAfficheRenvoieTiretSansLienTuteur()
    {
        Assert.Equal("—", CalculsPortail.ResoudrePremierTuteurAffiche([], [], EleveId));
    }

    [Fact]
    public void CreerEleveDemonstrationRenvoieAminataSouleymane()
    {
        var eleve = CalculsPortail.CreerEleveDemonstration();

        Assert.Equal("Aminata Souleymane", eleve.Nom);
        Assert.Equal("NE-LSA-2026-0107", eleve.Matricule);
        Assert.True(eleve.Actif);
    }
}
