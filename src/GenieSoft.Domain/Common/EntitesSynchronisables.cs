using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Common;

/// <summary>
/// Seule source de vérité "quelle table est synchronisable, et vers quel
/// type CLR" — utilisée par PousserChangementsHandler, TirerChangementsHandler
/// et MoteurSynchronisation pour router génériquement, sans branche par
/// entité. Les clés sont dérivées de Type.Name.ToLowerInvariant() — EXACTEMENT
/// comme OutboxSaveChangesInterceptor.Enfiler dérive ChangementSortant.NomTable
/// (donc "utilisateurrole", pas "utilisateur_role" qui est un nom de colonne
/// SQL, une convention différente).
/// </summary>
public static class EntitesSynchronisables
{
    private static readonly Type[] Types =
    [
        // Etablissement est le tenant racine : rien d'autre dans cette liste ne le
        // référence par FK, alors que des dizaines d'entités le référencent (via
        // EntiteEtablissement.EtablissementId) — doit rester en tête pour que
        // MoteurSynchronisation.PousserAsync (ObtenirOrdre) le pousse toujours avant
        // ce qui en dépend, y compris dans un amorçage offline qui crée Etablissement
        // + Utilisateur + UtilisateurRole dans un même SaveChanges (voir 2026-09-29).
        typeof(Etablissement),
        typeof(Eleve),
        typeof(Utilisateur),
        typeof(AcceptationConditions),
        typeof(Role),
        typeof(Permission),
        typeof(UtilisateurRole),
        typeof(RolePermission),
        typeof(AnneeScolaire),
        typeof(TypeFiliere),
        typeof(Filiere),
        typeof(StatutEnseignant),
        typeof(Enseignant),
        typeof(Matiere),
        typeof(NiveauClasse),
        typeof(Classe),
        typeof(AffectationEnseignant),
        typeof(EnseignantMatiere),
        typeof(EtablissementCycleActif),
        typeof(StatutEleve),
        typeof(Inscription),
        typeof(Tuteur),
        typeof(EleveTuteur),
        typeof(TypeDocument),
        typeof(DocumentEleve),
        typeof(HistoriqueScolaire),
        typeof(HistoriqueStatutEleve),
        typeof(MotifAbsence),
        typeof(Presence),
        typeof(HistoriquePresence),
        typeof(AutorisationSortie),
        typeof(AlerteAbsence),
        typeof(TypeIncident),
        typeof(IncidentDisciplinaire),
        typeof(TypeSanction),
        typeof(Sanction),
        typeof(PeriodeNotation),
        typeof(CoefficientMatiere),
        typeof(BaremeNotation),
        typeof(TypeEvaluation),
        typeof(Evaluation),
        typeof(Note),
        typeof(JournalAuditNotes),
        typeof(SynthesePeriodeEleve),
        typeof(TypeFrais),
        typeof(PeriodeFrais),
        typeof(ModePaiement),
        typeof(Echeancier),
        typeof(Recu),
        typeof(Paiement),
        typeof(CategorieDepense),
        typeof(Depense),
        typeof(RemunerationEnseignant),
        typeof(SyntheseFinanciereEleve),
        typeof(GabaritBulletin),
        typeof(Bulletin),
        typeof(LigneBulletin),
        typeof(SyntheseBulletin),
        typeof(AppreciationMatiere),
        typeof(DecisionConseilClasse),
        typeof(PeriodeEdt),
        typeof(CreneauEdt),
        typeof(DocumentGenere),
        typeof(CarteScolaire),
        typeof(VisuelOfficiel),
        typeof(PhotoEleve),
        typeof(JournalAudit),
        typeof(Appareil),
        typeof(JournalSynchronisation),
        typeof(JournalConflit),
        typeof(Stage),
        typeof(EtablissementTypeEnseignementActif),
        typeof(GrilleTarifaire),
        typeof(SessionExamen),
        typeof(CandidatExamen),
        // Finances, Travail 1 : après les élèves, classes, types et périodes de frais, années et modes de paiement qu'elles référencent.
        typeof(Remboursement),
        typeof(EcheanceFrais),
        typeof(ClasseExclueFrais),
    ];

    private static readonly Dictionary<string, Type> ParNomTable =
        Types.ToDictionary(t => t.Name.ToLowerInvariant());

    /// <summary>Position de chaque table dans <see cref="Types"/> — reflète l'ordre de
    /// dépendance entre entités (ex. Recu avant Paiement, que Paiement référence via
    /// RecuId). Utilisé par MoteurSynchronisation.PousserAsync pour trier l'envoi des
    /// changements en attente sans dépendre de l'horodatage d'enregistrement seul, qui
    /// peut être identique pour plusieurs entités créées dans le même SaveChanges.</summary>
    private static readonly Dictionary<string, int> OrdreParNomTable =
        Types.Select((t, i) => (Nom: t.Name.ToLowerInvariant(), Ordre: i))
            .ToDictionary(x => x.Nom, x => x.Ordre);

    /// <summary>Nom de chaque table synchronisée, tel qu'il circule dans les changements (nom du type en minuscules).</summary>
    public static IReadOnlyCollection<string> NomsDeTables => ParNomTable.Keys;

    public static Type? ObtenirType(string nomTable) => ParNomTable.GetValueOrDefault(nomTable);

    public static int ObtenirOrdre(string nomTable) => OrdreParNomTable.GetValueOrDefault(nomTable, int.MaxValue);
}
