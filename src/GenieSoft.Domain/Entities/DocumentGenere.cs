using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class DocumentGenere : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public string TypeDocument { get; private set; } = null!;
    public string? CheminFichier { get; private set; }
    public DateTime GenereLe { get; private set; }
    public Guid? GenerePar { get; private set; }

    private DocumentGenere()
    {
    }

    public DocumentGenere(Guid etablissementId, Guid eleveId, string typeDocument, Guid? generePar = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (string.IsNullOrWhiteSpace(typeDocument))
            throw new DomainException("Le type de document est obligatoire.");
        if (typeDocument.Length > 100)
            throw new DomainException("Le type de document ne peut pas dépasser 100 caractères.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        TypeDocument = typeDocument;
        GenerePar = generePar;
        DateCreation = DateTime.UtcNow;
        GenereLe = DateCreation;
    }
}
