using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

/// <summary>Trace qu'un utilisateur a accepté une version d'un document légal (conditions d'utilisation). Jamais modifiée : une
/// nouvelle version des conditions donne une nouvelle acceptation. Synchronisée comme le reste, pour qu'une acceptation faite hors
/// ligne parvienne au serveur, qui n'accepte que celle de l'utilisateur qui pousse (PousserChangementsHandler).</summary>
public sealed class AcceptationConditions : EntiteEtablissement
{
    public Guid UtilisateurId { get; private set; }
    public string Document { get; private set; } = string.Empty;
    public string Version { get; private set; } = string.Empty;
    public DateTime AccepteeLe { get; private set; }

    private AcceptationConditions()
    {
    }

    public AcceptationConditions(Guid etablissementId, Guid utilisateurId, string document, string version, DateTime maintenant)
    {
        if (utilisateurId == Guid.Empty)
            throw new DomainException("L'utilisateur qui accepte est obligatoire.");
        if (!DocumentsLegaux.EstConnu(document))
            throw new DomainException("Document légal inconnu.");
        if (string.IsNullOrWhiteSpace(version))
            throw new DomainException("La version du document est obligatoire.");
        Garde.Longueur(version, DocumentsLegaux.LongueurMaxVersion, "La version du document");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        UtilisateurId = utilisateurId;
        Document = document;
        Version = version.Trim();
        AccepteeLe = maintenant;
        DateCreation = maintenant;
    }
}
