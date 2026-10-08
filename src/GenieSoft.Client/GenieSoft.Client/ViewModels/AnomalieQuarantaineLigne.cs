using System;

namespace GenieSoft.Client.ViewModels;

/// <summary>Une ligne de quarantaine prête à l'affichage
/// (AnomaliesSynchronisationView, onglet Quarantaine — RAPPORT.md §19, V2) —
/// projection d'ElementQuarantaineDto. Immuable : contrairement à
/// AnomalieConflitLigne, aucune action n'existe encore en V2 sur une ligne de
/// quarantaine (visibilité seule, décision de portée délibérée — voir §8.3 :
/// « la visibilité de la quarantaine restant le rôle du futur écran »,
/// reprendre l'envoi est un chantier séparé, côté moteur de synchro).</summary>
public sealed class AnomalieQuarantaineLigne
{
    public Guid Id { get; }
    public string TableAffichee { get; }
    public string EnregistrementIdAffiche { get; }

    /// <summary>Identifiant complet (RAPPORT.md §77) — voir le commentaire
    /// jumeau sur AnomalieConflitLigne.</summary>
    public string EnregistrementIdComplet { get; }

    public string TypeOperationAffiche { get; }
    public string DateEnregistrementAffichee { get; }
    public int NbTentatives { get; }
    public string DerniereErreurAffichee { get; }
    public string DateQuarantaineAffichee { get; }

    public AnomalieQuarantaineLigne(
        Guid id, string tableAffichee, string enregistrementIdAffiche, string enregistrementIdComplet,
        string typeOperationAffiche, string dateEnregistrementAffichee, int nbTentatives,
        string derniereErreurAffichee, string dateQuarantaineAffichee)
    {
        Id = id;
        TableAffichee = tableAffichee;
        EnregistrementIdAffiche = enregistrementIdAffiche;
        EnregistrementIdComplet = enregistrementIdComplet;
        TypeOperationAffiche = typeOperationAffiche;
        DateEnregistrementAffichee = dateEnregistrementAffichee;
        NbTentatives = nbTentatives;
        DerniereErreurAffichee = derniereErreurAffichee;
        DateQuarantaineAffichee = dateQuarantaineAffichee;
    }
}
