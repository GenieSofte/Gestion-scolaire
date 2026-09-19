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
    ];

    private static readonly Dictionary<string, Type> ParNomTable =
        Types.ToDictionary(t => t.Name.ToLowerInvariant());

    public static Type? ObtenirType(string nomTable) => ParNomTable.GetValueOrDefault(nomTable);
}
