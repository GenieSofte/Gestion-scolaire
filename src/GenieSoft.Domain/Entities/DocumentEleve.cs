using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class DocumentEleve : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid TypeDocumentId { get; private set; }
    public string? CheminFichier { get; private set; }
    public bool Fourni { get; private set; }

    private DocumentEleve()
    {
    }

    public DocumentEleve(Guid etablissementId, Guid eleveId, Guid typeDocumentId, bool fourni = false, string? cheminFichier = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (typeDocumentId == Guid.Empty)
            throw new DomainException("Le type de document est obligatoire.");
        Garde.Longueur(cheminFichier, 500, "Le chemin du fichier");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        TypeDocumentId = typeDocumentId;
        Fourni = fourni;
        CheminFichier = cheminFichier;
        DateCreation = DateTime.UtcNow;
    }
}
