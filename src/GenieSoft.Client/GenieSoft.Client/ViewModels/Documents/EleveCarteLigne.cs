namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Une carte de la "Planche de classe" (carte-scolaire.html:166-245, une par
/// .id-card à l'intérieur de .id-card-grid). Les 10 instances construites par
/// CarteScolaireViewModel reprennent telles quelles les données de
/// démonstration de la maquette (noms, initiales, matricules) : aucune
/// donnée inventée.
///
/// Simple record positionnel (comme ClasseCarte, ClassesListeView) : rien
/// ici n'est mutable, cette grille n'a ni case à cocher ni tri, juste des
/// cartes affichées telles quelles.
///
/// Volontairement SANS propriété Classe ni Annee : les 10 cartes de la
/// maquette portent toutes "3ème A" (id-card-meta) et "2026-2027"
/// (id-card-footer, 2e colonne) — comme le nom d'établissement
/// "Complexe Scolaire Le Sahel" (id-card-etab), ces valeurs constantes sont
/// écrites en littéral dans le DataTemplate (CarteScolaireView.axaml)
/// plutôt que dupliquées sur les 10 lignes.
/// </summary>
/// <param name="Initiales">Initiales affichées dans id-card-photo (ex. "MA"
/// pour Moussa Abdou).</param>
/// <param name="Nom">Nom complet, id-card-name.</param>
/// <param name="Matricule">Numéro complet, colonne gauche d'id-card-footer
/// (ex. "NE-LSA-2026-0101").</param>
public sealed record EleveCarteLigne(string Initiales, string Nom, string Matricule);
