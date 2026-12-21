using System;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Une ligne du tableau "Génération par classe" (onglet Bulletins),
/// entièrement réelle depuis le 2026-09-20 (recommandation UX/UI validée) :
/// Effectif vient des inscriptions réelles, NombreBulletins/Statut de
/// GET /api/bulletins?classeId=&amp;periodeId=. "Moyenne de classe" n'est
/// affichée qu'une fois des bulletins générés (elle vient de
/// SyntheseBulletin.MoyenneClasse, pas d'un second calcul redondant) — avant
/// génération, "—" plutôt qu'une valeur approximative.
/// </summary>
public sealed record ClasseBulletinLigne(
    Guid ClasseId, string Classe, int Effectif, int NombreBulletins, string MoyenneAffichee, string StatutLibelle,
    string CeQuiManque = "", bool Incomplete = false, int NombreElevesPartis = 0)
{
    public const string LibelleAucunEleve = "Aucun élève inscrit.";
    public const string LibelleNonGenere = "Non généré";
    public const string LibelleGeneres = "Générés";
    public const string LibellePartiellementPublies = "Partiellement publiés";
    public const string LibellePublies = "Publiés";

    public bool AAuMoinsUnBulletin => NombreBulletins > 0;
    public string LibelleBouton => AAuMoinsUnBulletin ? "Régénérer" : "Générer";

    /// <summary>« Voir » reste offert pour les bulletins d'élèves passés dans une autre classe : rien n'est caché.</summary>
    public bool AVoir => AAuMoinsUnBulletin || NombreElevesPartis > 0;

    /// <summary>Une classe sans élève n'a rien à générer : le bouton disparaît, « Aucun élève inscrit » le dit.</summary>
    public bool AfficherGenerer => !AAuMoinsUnBulletin && Effectif > 0;

    // RAPPORT.md §110 (lot 1G) : le badge de statut prend une COULEUR selon l'état (il était toujours gris).
    public bool EstNonGenere => StatutLibelle == LibelleNonGenere;
    public bool EstGenere => StatutLibelle == LibelleGeneres;
    public bool EstPartiellementPublie => StatutLibelle == LibellePartiellementPublies;
    public bool EstPublie => StatutLibelle == LibellePublies;

    /// <summary>Travail 22b : l'état dit en mots ce qui manque (« Sans évaluation : Anglais, SVT. »).</summary>
    public bool ACeQuiManque => !string.IsNullOrEmpty(CeQuiManque);
}
