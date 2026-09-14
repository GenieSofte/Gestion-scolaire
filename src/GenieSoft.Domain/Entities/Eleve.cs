using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Eleve : EntiteEtablissement
{
    public string NumeroMatricule { get; private set; } = null!;
    public string Prenom { get; private set; } = null!;
    public string Nom { get; private set; } = null!;
    public DateTime DateNaissance { get; private set; }
    public string? Sexe { get; private set; }
    public Guid StatutEleveId { get; private set; }
    public bool Actif { get; private set; }

    private Eleve()
    {
    }

    public Eleve(
        Guid etablissementId,
        string numeroMatricule,
        string prenom,
        string nom,
        DateTime dateNaissance,
        Guid statutEleveId,
        string? sexe = null)
    {
        if (string.IsNullOrWhiteSpace(numeroMatricule))
            throw new DomainException("Le numéro matricule de l'élève est obligatoire.");
        if (string.IsNullOrWhiteSpace(prenom))
            throw new DomainException("Le prénom de l'élève est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'élève est obligatoire.");
        if (statutEleveId == Guid.Empty)
            throw new DomainException("Le statut de l'élève est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NumeroMatricule = numeroMatricule;
        Prenom = prenom;
        Nom = nom;
        DateNaissance = DateTime.SpecifyKind(dateNaissance, DateTimeKind.Utc);
        StatutEleveId = statutEleveId;
        Sexe = sexe;
        Actif = true;
        DateCreation = DateTime.UtcNow;
    }

    public void ChangerStatut(Guid nouveauStatutId, DateTime maintenant)
    {
        if (nouveauStatutId == Guid.Empty)
            throw new DomainException("Le nouveau statut de l'élève est obligatoire.");

        StatutEleveId = nouveauStatutId;
        MarquerModifie(maintenant);
    }
}
