using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class DocumentEleve : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid TypeDocumentId { get; private set; }
    public string? CheminFichier { get; private set; }
    public bool Fourni { get; private set; }

    /// <summary>Quand la pièce a été marquée fournie (null tant qu'elle ne l'est pas).</summary>
    public DateTime? DateFourniture { get; private set; }

    /// <summary>Qui l'a marquée fournie (nom affiché du compte) : en cas de litige, on sait qui a vu le papier.</summary>
    public string? FourniPar { get; private set; }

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
        if (fourni) DateFourniture = DateCreation;
    }

    /// <summary>Le papier a été vu au guichet : la pièce est fournie, sans fichier obligatoire.</summary>
    public void MarquerFourni(DateTime maintenant, string? par)
    {
        Garde.Longueur(par, 150, "Le nom de la personne");
        Fourni = true;
        DateFourniture = maintenant;
        FourniPar = string.IsNullOrWhiteSpace(par) ? null : par.Trim();
        DateModification = maintenant;
    }

    /// <summary>Annule un marquage fait par erreur : la pièce redevient à fournir.</summary>
    public void RetirerFourniture(DateTime maintenant)
    {
        Fourni = false;
        DateFourniture = null;
        FourniPar = null;
        DateModification = maintenant;
    }
}
