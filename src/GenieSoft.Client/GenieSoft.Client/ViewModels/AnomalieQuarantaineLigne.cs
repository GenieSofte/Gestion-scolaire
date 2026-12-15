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
    /// <summary>Voir le commentaire jumeau sur AnomalieConflitLigne (RAPPORT.md §77, §225).</summary>
    public string EnregistrementAffiche { get; }

    /// <summary>Le nom en entier puis l'identifiant complet — voir le commentaire jumeau sur AnomalieConflitLigne.</summary>
    public string InfobulleEnregistrement { get; }

    public string TypeOperationAffiche { get; }
    public string DateEnregistrementAffichee { get; }
    public int NbTentatives { get; }
    public string DerniereErreurAffichee { get; }
    public string DateQuarantaineAffichee { get; }

    public AnomalieQuarantaineLigne(
        Guid id, string tableAffichee, string enregistrementAffiche, string infobulleEnregistrement,
        string typeOperationAffiche, string dateEnregistrementAffichee, int nbTentatives,
        string derniereErreurAffichee, string dateQuarantaineAffichee)
    {
        Id = id;
        TableAffichee = tableAffichee;
        EnregistrementAffiche = enregistrementAffiche;
        InfobulleEnregistrement = infobulleEnregistrement;
        TypeOperationAffiche = typeOperationAffiche;
        DateEnregistrementAffichee = dateEnregistrementAffichee;
        NbTentatives = nbTentatives;
        DerniereErreurAffichee = derniereErreurAffichee;
        DateQuarantaineAffichee = dateQuarantaineAffichee;
    }
}
