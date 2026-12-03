using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Bulletins;

/// <summary>Les deux modèles prêts à l'emploi (RAPPORT.md §114.6.2), qui reproduisent à l'identique les deux bulletins réels
/// analysés au §114.4. Une école en duplique un et l'ajuste dans Paramètres › Bulletins.</summary>
public static class ModelesBulletinPrets
{
    public const string NomCollegeLycee = "Collège / lycée — composition et rang";
    public const string NomFormationProfessionnelle = "Formation professionnelle — moyenne des devoirs et rang";

    /// <summary>Bulletin 1 (CES Ibil) : notes de classe et composition à poids égaux, composante absente ignorée (EPS),
    /// matière sans note « NC », rangs général et par matière, notes affichées multipliées par le coefficient.</summary>
    public static DefinitionModeleBulletin CollegeLycee { get; } = new(
        DefinitionModeleBulletin.VersionSchemaCourante,
        new ReglesCalculBulletin(
            Composantes:
            [
                new DefinitionComposante("CLASSE", "Notes de classe", [CategorieEvaluation.Devoir, CategorieEvaluation.Interrogation, CategorieEvaluation.Pratique], 1m),
                new DefinitionComposante("COMPO", "Composition", [CategorieEvaluation.Composition, CategorieEvaluation.Examen], 1m),
            ],
            MoyenneComposante: ModeMoyenneComposante.Ponderee,
            ComposanteAbsente: RegleComposanteAbsente.Ignoree,
            MatiereSansNote: RegleMatiereSansNote.NonClasse,
            RangGeneral: true,
            RangParMatiere: true,
            MoyenneAnnuelle: ModeMoyenneAnnuelle.MoyennePeriodes,
            PoidsPeriodes: [],
            Distinctions:
            [
                new DefinitionDistinction("Tableau d'honneur", 12m),
                new DefinitionDistinction("Encouragements", 14m),
                new DefinitionDistinction("Félicitations", 16m),
            ],
            SeuilDecision: null,
            LibelleDecisionFavorable: "Passe",
            LibelleDecisionDefavorable: "Redouble",
            AutresDecisions: ["Exclu"]),
        new PresentationBulletin(
            Titre: "Bulletin semestriel",
            LignesEntete: [],
            NotesMultipliees: true,
            ColonnePoints: false,
            AppreciationParMatiere: true,
            EchelleAppreciation:
            [
                new SeuilLibelle(0m, "Très insuffisant"),
                new SeuilLibelle(8m, "Faible"),
                new SeuilLibelle(10m, "Passable"),
                new SeuilLibelle(12m, "Assez bien"),
                new SeuilLibelle(14m, "Bien"),
                new SeuilLibelle(16m, "Très bien"),
            ],
            ColonneVisa: true,
            ChoixConduite: ["Bien", "Passable", "Mal", "Avertissement", "Blâme"],
            ChoixTravail: ["Avertissement", "Blâme"],
            AppreciationGenerale: true));

    /// <summary>Bulletin 2 (EPP Aigle) : une seule composante « Moyenne des devoirs », matière sans note comptée 0
    /// (coefficient gardé), rang général et par matière (Travail 8), moyenne annuelle (MS1 + MS2) / 2, colonne des points.</summary>
    public static DefinitionModeleBulletin FormationProfessionnelle { get; } = new(
        DefinitionModeleBulletin.VersionSchemaCourante,
        new ReglesCalculBulletin(
            Composantes:
            [
                new DefinitionComposante(
                    "DEVOIRS", "Moyenne des devoirs",
                    [CategorieEvaluation.Devoir, CategorieEvaluation.Interrogation, CategorieEvaluation.Composition, CategorieEvaluation.Examen, CategorieEvaluation.Pratique],
                    1m),
            ],
            MoyenneComposante: ModeMoyenneComposante.Ponderee,
            ComposanteAbsente: RegleComposanteAbsente.Ignoree,
            MatiereSansNote: RegleMatiereSansNote.CompteZero,
            RangGeneral: true,
            RangParMatiere: true,
            MoyenneAnnuelle: ModeMoyenneAnnuelle.MoyennePeriodes,
            PoidsPeriodes: [],
            Distinctions: [],
            SeuilDecision: null,
            LibelleDecisionFavorable: "Admis(e)",
            LibelleDecisionDefavorable: "Refusé(e)",
            AutresDecisions: []),
        new PresentationBulletin(
            Titre: "Bulletin de notes",
            LignesEntete: [],
            NotesMultipliees: false,
            ColonnePoints: true,
            AppreciationParMatiere: false,
            EchelleAppreciation: [],
            ColonneVisa: false,
            ChoixConduite: ["Mauvaise", "Assez bonne", "Passable", "Bonne"],
            ChoixTravail: ["Mauvais", "Assez bon", "Passable", "Bon"],
            AppreciationGenerale: true,
            Disposition: DispositionBulletin.Professionnelle));
}
