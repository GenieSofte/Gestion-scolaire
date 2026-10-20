namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Une ligne du tableau de notes du bulletin — réelle depuis le 2026-09-20
/// (recommandation UX/UI validée), résolue depuis LigneBulletinDto
/// (GET /api/bulletins). "Points" (Note × Coefficient) n'est stocké nulle
/// part côté serveur : calculé ici à l'affichage, comme Cycles/Coefficient
/// pour les Matières (même politique de dérivation plutôt que de stockage
/// redondant).
/// </summary>
public sealed record MatiereNoteLigne(
    string Matiere, string Coefficient, string Note, string Points, string Appreciation,
    string MoyenneClasse = "—", string RangMatiere = "—");
