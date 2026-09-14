namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Alimente TableauDeBordEnseignantView (tâche E3, P2a) : variante du tableau
/// de bord pour un enseignant (Zeinabou Moussa, professeure principale de
/// 3ème A ; tableau-de-bord-enseignant.html:92-207).
///
/// Contrairement à TableauDeBordViewModel (E2), cette classe ne porte AUCUNE
/// propriété : cet écran n'a ni Donut ni MiniCourbe (pas pertinents pour un
/// seul enseignant, brief E3) — les deux seules raisons d'être de
/// TableauDeBordViewModel. Tout le reste (StatCard ×4, emploi du temps du
/// jour, mes classes, attention requise, accès rapides) est, exactement comme
/// pour E2, écrit directement en littéraux dans la vue : aucune section ne
/// porte de collection liée dans le brief (2 lignes d'emploi du temps, 2
/// cartes de classe, 2 items d'attention, 3 accès rapides, tous fixes). Même
/// raisonnement documenté que UtilisateursFicheViewModel/MatieresFicheViewModel
/// pour une fiche entièrement démonstrative — sauf que cet écran n'a même pas
/// de fil d'Ariane à porter. Classe conservée (plutôt qu'omise) parce que le
/// brief la liste explicitement parmi les fichiers à créer, et pour que
/// TableauDeBordEnseignantView.axaml garde le même idiome DataContext que
/// tous les autres écrans du projet (x:DataType + instanciation directe).
/// </summary>
public sealed class TableauDeBordEnseignantViewModel;
