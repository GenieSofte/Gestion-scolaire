namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Une ligne du tableau de notes du bulletin (bulletin.html:127-189, une par
/// &lt;tr&gt; du tbody de .simple-table). Les 9 lignes construites par
/// BulletinViewModel reprennent telles quelles les données de démonstration
/// de la maquette : aucune donnée inventée. La ligne "Total" (:192-198) n'est
/// PAS une instance de ce type — une seule ligne fixe hors collection, posée
/// directement dans BulletinView.axaml (voir son commentaire).
///
/// Même patron que NoteLigne (ViewModels/Eleves, tâche C3) : un simple record
/// positionnel, rien n'est mutable ici (pas de saisie, pas de tri).
/// Distinct de NoteLigne par la colonne Points, absente du relevé de
/// ElevesFicheView mais présente ici (bulletin.html:122, "Points" —
/// Note × Coefficient).
/// </summary>
public sealed record MatiereNoteLigne(string Matiere, string Coefficient, string Note, string Points, string Appreciation);
