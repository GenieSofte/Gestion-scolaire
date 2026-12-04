using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

/// <summary>Un document déposé pour un enseignant (diplôme, contrat de
/// travail...). Le contenu binaire est stocké directement en base (bytea) —
/// ce projet n'a aucun stockage fichier externe existant à réutiliser, et un
/// document de ce type (PDF/image, quelques Mo) reste raisonnable en base.</summary>
public sealed class DocumentEnseignant : EntiteEtablissement
{
    public Guid EnseignantId { get; private set; }
    public string Type { get; private set; } = null!;
    public string NomFichier { get; private set; } = null!;
    public string TypeContenu { get; private set; } = null!;
    public byte[] Contenu { get; private set; } = null!;

    /// <summary>Travail 13c : empreinte SHA-256 (hex) et taille du fichier ; la base ne garde plus le contenu quand il est confié au
    /// stockage de fichiers du serveur (<see cref="CleStockage"/> renseignée, <see cref="Contenu"/> vide).</summary>
    public string Empreinte { get; private set; } = "";
    public long Taille { get; private set; }
    public string? CleStockage { get; private set; }

    public void ConfierAuStockage(string cle)
    {
        if (string.IsNullOrWhiteSpace(cle)) throw new DomainException("La clé de stockage est obligatoire.");
        CleStockage = cle;
        Contenu = [];
    }

    private DocumentEnseignant()
    {
    }

    /// <summary>Le type de contenu n'est plus fourni par l'appelant : il est déduit des octets (<see cref="ReglesDocumentEnseignant"/>),
    /// et le nom de fichier est nettoyé.</summary>
    public DocumentEnseignant(Guid etablissementId, Guid enseignantId, string type, string nomFichier, byte[] contenu)
    {
        if (enseignantId == Guid.Empty)
            throw new DomainException("L'enseignant est obligatoire.");
        if (string.IsNullOrWhiteSpace(type))
            throw new DomainException("Le type de document est obligatoire.");
        if (contenu is null || contenu.Length == 0)
            throw new DomainException("Le contenu du fichier est obligatoire.");
        if (contenu.Length > ReglesDocumentEnseignant.TailleMaxOctets)
            throw new DomainException("Le fichier ne doit pas dépasser 10 Mo.");

        var nom = ReglesDocumentEnseignant.NettoyerNom(nomFichier);
        if (nom.Length == 0)
            throw new DomainException("Le nom du fichier est obligatoire.");

        var format = ReglesDocumentEnseignant.DetecterFormat(contenu)
            ?? throw new DomainException($"Le contenu de « {nom} » ne correspond pas à un fichier PDF, JPG ou PNG valide.");
        if (!ReglesDocumentEnseignant.ExtensionCorrespond(nom, format))
            throw new DomainException($"L'extension de « {nom} » ne correspond pas à son contenu.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EnseignantId = enseignantId;
        Type = type;
        NomFichier = nom;
        TypeContenu = format;
        Contenu = contenu;
        Empreinte = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(contenu)).ToLowerInvariant();
        Taille = contenu.Length;
        DateCreation = DateTime.UtcNow;
    }
}
