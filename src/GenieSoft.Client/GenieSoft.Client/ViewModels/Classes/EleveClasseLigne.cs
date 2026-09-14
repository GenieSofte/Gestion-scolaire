namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Une ligne du tableau "Élèves de la classe" de la fiche classe
/// (classes-fiche.html:153-172, une par &lt;tr&gt; du tableau .simple-table,
/// 10 lignes de démonstration sur les 40 élèves réels de la classe — voir le
/// texte "10 sur 40 élèves affichés." posé sous le tableau dans
/// ClassesFicheView.axaml). Reprend telles quelles les données de la
/// maquette : aucune donnée inventée.
///
/// Nommée EleveClasseLigne (pas EleveLigne) pour ne pas entrer en collision
/// de lecture avec ViewModels.Eleves.EleveLigne : les deux vivent dans des
/// espaces de noms distincts (aucun conflit de compilation possible), mais
/// un nom partagé aurait été trompeur au grep — celle-ci n'a ni case à
/// cocher, ni statut de paiement, ni les autres colonnes de la liste Élèves,
/// seulement Nom et Matricule.
/// </summary>
public sealed record EleveClasseLigne(string Nom, string Matricule);
