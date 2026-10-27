using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Type de document agrégé dans l'écran Documents — réécriture du
/// 2026-09-20 (recommandation UX/UI validée). Bulletin/Reçu viennent de leurs
/// modules respectifs (Notes/Finances) ; Certificat/CarteScolaire
/// viennent de GET /api/documents-generes (aucun autre enum serveur
/// n'existe : TypeDocument y est une simple string libre, voir
/// DocumentsViewModel). « Attestation » a été supprimé le 2026-10-23 (Point
/// 14.3, RAPPORT.md §124) : les anciens documents « attestation_scolarite »
/// restent lisibles, affichés comme des certificats.</summary>
public enum TypeDocument
{
    Bulletin,
    Recu,
    Certificat,
    CarteScolaire,
}

/// <summary>
/// Une ligne du tableau Documents — réécriture complète du 2026-09-20
/// (recommandation UX/UI validée), remplaçant les 7 lignes figées de la
/// première transcription. Porte désormais assez de données réelles
/// (élève/matricule/classe) pour que <see cref="DocumentsViewModel"/> puisse
/// reconstruire un contenu téléchargeable honnête pour les types non
/// consultables (Certificat/CarteScolaire).
/// </summary>
public partial class DocumentLigne : ObservableObject
{
    /// <summary>Identifiant de la ligne source (RecuId, BulletinId ou
    /// DocumentGenereId selon <see cref="Type"/>) — utile comme clé stable
    /// pour le tri/la sélection, pas pour la navigation (voir
    /// <see cref="BulletinId"/>/<see cref="RecuId"/>).</summary>
    public Guid Id { get; }

    public Guid EleveId { get; }

    /// <summary>Non nul seulement pour <see cref="TypeDocument.Bulletin"/> —
    /// couple attendu par ContexteBulletin.Prochain.</summary>
    public Guid? BulletinId { get; }

    /// <summary>Non nul seulement pour <see cref="TypeDocument.Recu"/> —
    /// attendu par ContexteRecu.Prochain.</summary>
    public Guid? RecuId { get; }

    /// <summary>Nom affiché dans cell-primary (ex. "Bulletin Trimestre 1
    /// 2026–2027", "Reçu N° REC-2026-000118", "Certificat de scolarité").</summary>
    public string Nom { get; }

    /// <summary>Initiales affichées dans l'avatar (ex. "BU", "RE", "CE", "CA").</summary>
    public string Initiales { get; }

    public TypeDocument Type { get; }

    public string TypeLibelle => Type switch
    {
        TypeDocument.Bulletin => "Bulletin",
        TypeDocument.Recu => "Reçu",
        TypeDocument.Certificat => "Certificat",
        TypeDocument.CarteScolaire => "Carte scolaire",
        _ => string.Empty,
    };

    public bool EstBadgeInfo => Type == TypeDocument.Bulletin;

    public bool EstBadgeSuccess => Type == TypeDocument.Recu;

    public bool EstBadgeNeutral => Type is TypeDocument.Certificat or TypeDocument.CarteScolaire;

    /// <summary>Nom complet de l'élève concerné (ex. "Aminata Souleymane") —
    /// séparé de <see cref="Eleve"/> (qui ajoute la classe) pour servir tel
    /// quel au contenu du document téléchargeable.</summary>
    public string NomEleve { get; }

    public string Matricule { get; }

    public string Classe { get; }

    /// <summary>Colonne "Élève concerné" (ex. "Aminata Souleymane · 3ème A").</summary>
    public string Eleve => $"{NomEleve} · {Classe}";

    /// <summary>Date réelle du document (émission du reçu, fin de la période
    /// notée pour un bulletin, ou génération pour un document généré) — sert
    /// au tri de colonne, voir <see cref="Date"/> pour l'affichage formaté.</summary>
    public DateTime DateValeur { get; }

    public string Date { get; }

    /// <summary>Précision sous le nom (« Établie par Moussa Garba » pour une carte du registre) ; null sinon.</summary>
    public string? Detail { get; }

    public bool AUnDetail => Detail is not null;

    /// <summary>Une carte du registre des cartes scolaires (RAPPORT.md §127.6-D, lot 3), et non un document généré.</summary>
    public bool EstRegistreCarte { get; }

    /// <summary>"Voir" navigue vers l'écran réel du document : le bulletin, le reçu, ou la carte de l'élève (lot 3), où elle s'imprime à nouveau,
    /// se remplace ou se déclare perdue.</summary>
    public bool EstConsultable => Type is TypeDocument.Bulletin or TypeDocument.Recu or TypeDocument.CarteScolaire;

    /// <summary>"Supprimer" : seulement un document généré par cet écran (certificat, ou ancienne carte générée sans numéro). Une carte du
    /// registre ne se supprime jamais : elle se remplace ou se déclare perdue.</summary>
    public bool EstTelechargeable => Type == TypeDocument.Certificat || (Type == TypeDocument.CarteScolaire && !EstRegistreCarte);

    /// <summary>Certificat de scolarité : « Télécharger » propose le PDF, le Word et l'impression (Point 14.4, RAPPORT.md §124).</summary>
    public bool EstCertificat => Type == TypeDocument.Certificat;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public DocumentLigne(
        Guid id, Guid eleveId, Guid? bulletinId, Guid? recuId, string nom, string initiales, TypeDocument type,
        string nomEleve, string matricule, string classe, DateTime dateValeur, string date, string? detail = null, bool estRegistreCarte = false)
    {
        Detail = detail;
        EstRegistreCarte = estRegistreCarte;
        Id = id;
        EleveId = eleveId;
        BulletinId = bulletinId;
        RecuId = recuId;
        Nom = nom;
        Initiales = initiales;
        Type = type;
        NomEleve = nomEleve;
        Matricule = matricule;
        Classe = classe;
        DateValeur = dateValeur;
        Date = date;
    }
}
