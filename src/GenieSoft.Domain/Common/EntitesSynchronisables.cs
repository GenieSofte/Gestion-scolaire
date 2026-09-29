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
        typeof(Eleve),
        typeof(Utilisateur),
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
        typeof(EtablissementCycleActif),
        typeof(StatutEleve),
        typeof(Inscription),
        typeof(Tuteur),
        typeof(EleveTuteur),
        typeof(DocumentEleve),
        typeof(HistoriqueScolaire),
        typeof(HistoriqueStatutEleve),
        typeof(MotifAbsence),
        typeof(Presence),
        typeof(AutorisationSortie),
        typeof(AlerteAbsence),
        typeof(TypeIncident),
        typeof(IncidentDisciplinaire),
        typeof(TypeSanction),
        typeof(Sanction),
        typeof(TypeDocument),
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
        typeof(SyntheseFinanciereEleve),
        typeof(GabaritBulletin),
        typeof(Bulletin),
        typeof(LigneBulletin),
        typeof(SyntheseBulletin),
        typeof(CreneauEdt),
        typeof(DocumentGenere),
        typeof(JournalAudit),
        typeof(JournalSynchronisation),
        typeof(JournalConflit),
        typeof(Appareil),
        typeof(Stage),
        typeof(EtablissementTypeEnseignementActif),
        typeof(GrilleTarifaire),
        typeof(Etablissement),
        typeof(SessionExamen),
        typeof(CandidatExamen),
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

    public static Type? ObtenirType(string nomTable) => ParNomTable.GetValueOrDefault(nomTable);

    public static int ObtenirOrdre(string nomTable) => OrdreParNomTable.GetValueOrDefault(nomTable, int.MaxValue);
}
