using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Regroupe tous les tests qui mutent un état statique global partagé par
/// plusieurs écrans/services — <see cref="GenieSoft.Client.Services.SessionUtilisateur"/>,
/// n'importe laquelle des classes <c>Contexte*.Prochain</c> (une par écran,
/// mais lues/écrites par des tests qui n'appartiennent pas forcément au même
/// fichier — ex. <c>ContextePortailEleve</c> est mutée à la fois par
/// <c>ElevesFicheViewModelPortailsTests</c> et par
/// <c>PortailEleveViewModelTests</c>/<c>PortailParentViewModelTests</c>, qui
/// mutent eux-mêmes <c>SessionUtilisateur</c>), et
/// <see cref="GenieSoft.Client.Configuration.ConfigurationClient"/> (mutée
/// via <c>ConfigurationClientDeTest</c>, elle-même pontée vers
/// <c>SessionUtilisateur</c> par <c>ServiceAuthLocaleTests</c>, qui mute les
/// deux).
///
/// Ces trois familles d'état ont été isolées séparément à mesure qu'elles
/// étaient découvertes (RAPPORT.md §23.6 pour ConteneurApplication,
/// `ConfigurationClientCollection` pour ConfigurationClient), sans qu'un état
/// statique donné soit toujours isolé contre TOUS les autres tests qui le
/// partagent transitivement — plusieurs fichiers touchent plus d'un de ces
/// trois états à la fois, et xUnit ne permet qu'une seule collection nommée
/// par classe de test. Regrouper séparément par état exact aurait donc laissé
/// des sous-groupes non isolés entre eux (ex. isoler seulement les tests
/// `Contexte*` sans isoler aussi tout ce qui touche `SessionUtilisateur`
/// n'empêche pas un test `SessionUtilisateur` de s'exécuter en parallèle
/// d'un test `Contexte*` qui, via un fichier pont, touche aussi
/// `SessionUtilisateur`). D'où une seule collection couvrant l'union des
/// trois — cause probable de la contention documentée à plusieurs reprises
/// dans ce rapport (§23.4, §24.4 : DocumentsViewModelTests,
/// JournalAuditViewModelTests, MatieresFicheViewModelTests, NotesViewModelTests,
/// PresencesViewModelTests, échouant de façon intermittente sous exécution
/// parallèle puis passant systématiquement en isolation).
///
/// <see cref="GenieSoft.Client.Composition.ConteneurApplication"/> reste
/// isolée séparément (voir `ConteneurApplicationTests`) : aucun fichier ne
/// pontait les deux au moment de cette revue (2026-09-28).
/// </summary>
[CollectionDefinition("État applicatif statique séquentiel", DisableParallelization = true)]
public class EtatApplicatifStatiqueCollection;
