namespace GenieSoft.Client.ViewModels.Etats;

/// <summary>
/// Alimente EtatsView : le contenu de &lt;main class="main-content"&gt; de
/// etats.html (300 lignes, tâche F7 — écran de RÉFÉRENCE, pas un écran
/// métier). 5 onglets, chacun figeant un état-limite système (vide,
/// chargement, erreur, hors ligne, accès refusé) : AUCUNE valeur affichée
/// ne varie jamais d'une ouverture à l'autre (contrairement à
/// ExamensViewModel, qui porte malgré tout deux petites collections de
/// candidats) — même le "8"/tableau de PresencesView ne s'applique pas ici.
/// Classe intentionnellement VIDE plutôt qu'omise : le brief demande un
/// fichier ViewModels/Etats/EtatsViewModel.cs dédié (cohérence avec la
/// convention "un ViewModel par écran" du reste du portage, x:DataType y
/// compris), mais fabriquer des propriétés bindables pour du texte figé
/// irait à l'encontre du YAGNI déjà pratiqué (voir le commentaire de tête
/// d'ExamensViewModel) — tout le contenu de cet écran vit donc en littéral
/// direct dans EtatsView.axaml.
/// </summary>
public sealed class EtatsViewModel
{
}
