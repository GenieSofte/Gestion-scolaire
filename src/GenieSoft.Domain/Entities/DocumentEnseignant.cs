using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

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

    private DocumentEnseignant()
    {
    }

    public DocumentEnseignant(Guid etablissementId, Guid enseignantId, string type, string nomFichier, string typeContenu, byte[] contenu)
    {
        if (enseignantId == Guid.Empty)
            throw new DomainException("L'enseignant est obligatoire.");
        if (string.IsNullOrWhiteSpace(type))
            throw new DomainException("Le type de document est obligatoire.");
        if (string.IsNullOrWhiteSpace(nomFichier))
            throw new DomainException("Le nom du fichier est obligatoire.");
        if (string.IsNullOrWhiteSpace(typeContenu))
            throw new DomainException("Le type de contenu du fichier est obligatoire.");
        if (contenu is null || contenu.Length == 0)
            throw new DomainException("Le contenu du fichier est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EnseignantId = enseignantId;
        Type = type;
        NomFichier = nomFichier;
        TypeContenu = typeContenu;
        Contenu = contenu;
        DateCreation = DateTime.UtcNow;
    }
}
