using System;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Une carte de la grille de classes (classes.html, une par .class-card),
/// construite à partir de l'Api réelle (GET /api/classes via
/// <see cref="Services.ServiceClasses"/>).
///
/// Ne porte que les champs que l'Api fournit aujourd'hui (nom, type
/// d'enseignement, capacité) — "Salle", "Professeur(e) principal(e)" et
/// "Effectif actuel / barre de progression" de la maquette d'origine ont été
/// retirés : aucun des trois n'existe sur l'entité Classe (la salle n'est
/// stockée nulle part ; le professeur principal se déduit d'une
/// AffectationEnseignant séparée ; l'effectif inscrit se déduit des
/// Inscriptions), donc les afficher ici produirait une donnée inventée plutôt
/// qu'une vraie limite contournable — même collapse honnête que
/// EleveLigne (voir son commentaire de tête, colonnes Classe/Tuteur/Statut
/// paiement/Dernière activité). Les actions purement locales de la carte
/// (menu "…", bouton "Voir la classe") restent en revanche affichées dans
/// ClassesListeView : elles ne dépendent d'aucun de ces champs retirés.
/// </summary>
/// <param name="Id">Identifiant de la classe.</param>
/// <param name="Nom">Nom de la classe (class-card-title, ex. "6ème A").</param>
/// <param name="TypeEnseignement">Type d'enseignement (général/professionnel).</param>
/// <param name="Capacite">Capacité maximale, si renseignée.</param>
public sealed record ClasseCarte(Guid Id, string Nom, TypeEnseignementApi TypeEnseignement, int? Capacite)
{
    public string TypeEnseignementLibelle => TypeEnseignement switch
    {
        TypeEnseignementApi.General => "Général",
        TypeEnseignementApi.Professionnel => "Professionnel",
        _ => string.Empty,
    };

    public string TexteCapacite => Capacite is { } c ? $"{c} places maximum" : "Capacité non renseignée";
}
