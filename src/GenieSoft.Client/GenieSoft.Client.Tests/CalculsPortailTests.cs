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

    [Fact]
    public void ResoudreClasseAfficheeRenvoieLaClasseDeLaDerniereInscriptionQuandPlusieursExistent()
    {
        // Cas de couverture : vérifier que LastOrDefault est utilisé, pas FirstOrDefault
        // Placement : inscription la plus ANCIENNE EN PREMIER (2025-2026)
        // suivi de l'inscription la plus RÉCENTE EN DEUXIÈME (2026-2027)
        // Si on utilisait FirstOrDefault, on obtiendrait "4ème B" (mauvais)
        // Avec LastOrDefault, on doit obtenir "3ème A" (correct)
        var annee2025Id = Guid.NewGuid();
        var annee2026Id = Guid.NewGuid();
        var classe2025Id = Guid.NewGuid();
        var classe2026Id = Guid.NewGuid();

        var inscriptions = new[]
        {
            // Inscription 2025-2026 (la plus ancienne) — EN PREMIER
            new InscriptionApiDto(Guid.NewGuid(), EleveId, annee2025Id, classe2025Id, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            // Inscription 2026-2027 (la plus récente) — EN DEUXIÈME
            new InscriptionApiDto(Guid.NewGuid(), EleveId, annee2026Id, classe2026Id, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        };

        var classes = new[]
        {
            new ClasseApiDto(classe2025Id, "4ème B", Guid.NewGuid(), null, annee2025Id, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 5"),
            new ClasseApiDto(classe2026Id, "3ème A", Guid.NewGuid(), null, annee2026Id, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7"),
        };

        // Doit retourner "3ème A" (la dernière inscription en position = 2026-2027), pas "4ème B" (la première)
        Assert.Equal("3ème A", CalculsPortail.ResoudreClasseAffichee(inscriptions, classes, EleveId));
    }

    [Fact]
    public void ConstruireVersementsTrieParEcheanceCroissantePasParPositionEnEntree()
    {
        // Cas de couverture : vérifier que le tri par échéance croissante fonctionne
        // Placement : l'échéancier avec l'échéance la PLUS TARDIVE (2026-12-15) EN PREMIER
        // suivi de celui avec l'échéance la PLUS PROCHE (2026-08-20) EN DEUXIÈME
        var echeancier2026Id = Guid.NewGuid();
        var echeancier2026_08Id = Guid.NewGuid();

        var echeanciers = new[]
        {
            // Échéancier avec échéance 2026-12-15 (la PLUS TARDIVE) — EN PREMIER en entrée
            new EcheancierApiDto(echeancier2026Id, EleveId, Guid.NewGuid(), Guid.NewGuid(), 100_000m, new DateTime(2026, 12, 15), 0m, 100_000m, StatutEcheancierApi.Actif),
            // Échéancier avec échéance 2026-08-20 (la PLUS PROCHE) — EN DEUXIÈME en entrée
            new EcheancierApiDto(echeancier2026_08Id, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 8, 20), 60_000m, 0m, StatutEcheancierApi.Solde),
        };

        var lignes = CalculsPortail.ConstruireVersements(echeanciers, [], EleveId);

        // En sortie, doit être triés par échéance croissante : 2026-08-20 EN PREMIER, 2026-12-15 EN DEUXIÈME
        Assert.Equal(2, lignes.Count);
        // lignes[0] doit correspondre à l'échéancier 2026-08-20 (montant 60 000)
        Assert.Equal("60 000 FCFA", lignes[0].Montant);
        // lignes[1] doit correspondre à l'échéancier 2026-12-15 (montant 100 000)
        Assert.Equal("100 000 FCFA", lignes[1].Montant);
    }

    [Fact]
    public void ResoudrePremierTuteurAfficheRetourneUnSeulTuteurQuandPlusieursExistent()
    {
        // Cas de couverture : vérifier que FirstOrDefault retourne le PREMIER tuteur seulement,
        // pas une agrégation, et que le filtre par EleveId fonctionne indépendamment
        var tuteur1Id = Guid.NewGuid();
        var tuteur2Id = Guid.NewGuid();

        var liens = new[]
        {
            // Lien de l'élève actuel au PREMIER tuteur
            new EleveTuteurApiDto(Guid.NewGuid(), EleveId, tuteur1Id, true, 1),
            // Lien de l'élève actuel au DEUXIÈME tuteur
            new EleveTuteurApiDto(Guid.NewGuid(), EleveId, tuteur2Id, true, 2),
            // Lien d'un AUTRE élève au PREMIER tuteur — ne doit pas polluer le résultat
            new EleveTuteurApiDto(Guid.NewGuid(), AutreEleveId, tuteur1Id, true, 1),
        };

        var tuteurs = new[]
        {
            new TuteurApiDto(tuteur1Id, "Ibrahim", "Souleymane", "Père", "90000000", null, true),
            new TuteurApiDto(tuteur2Id, "Zahra", "Souleymane", "Mère", "91234567", null, true),
        };

        // Doit retourner le PREMIER tuteur de l'élève, pas le deuxième, pas une agrégation
        var resultat = CalculsPortail.ResoudrePremierTuteurAffiche(liens, tuteurs, EleveId);
        Assert.Equal("Tuteur : Ibrahim Souleymane", resultat);
    }
}
