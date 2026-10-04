using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Enseignant : EntiteEtablissement
{
    public string? CodeEnseignant { get; private set; }
    public string Prenom { get; private set; } = null!;
    public string Nom { get; private set; } = null!;
    public string? Sexe { get; private set; }
    public string? Telephone { get; private set; }
    public string? Qualification { get; private set; }
    public Guid StatutEnseignantId { get; private set; }
    public string? Specialite { get; private set; }
    public string? Email { get; private set; }
    public bool Actif { get; private set; }

    private Enseignant()
    {
    }

    public Enseignant(
        Guid etablissementId,
        string prenom,
        string nom,
        Guid statutEnseignantId,
        string? codeEnseignant = null,
        string? sexe = null,
        string? telephone = null,
        string? qualification = null,
        string? specialite = null,
        string? email = null)
    {
        if (string.IsNullOrWhiteSpace(prenom))
            throw new DomainException("Le prénom de l'enseignant est obligatoire.");
        if (prenom.Length > 100)
            throw new DomainException("Le prénom de l'enseignant ne doit pas dépasser 100 caractères.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'enseignant est obligatoire.");
        if (nom.Length > 100)
            throw new DomainException("Le nom de l'enseignant ne doit pas dépasser 100 caractères.");
        if (statutEnseignantId == Guid.Empty)
            throw new DomainException("Le statut de l'enseignant est obligatoire.");
        if (codeEnseignant is { Length: > 50 })
            throw new DomainException("Le code de l'enseignant ne doit pas dépasser 50 caractères.");
        if (sexe is { Length: > 10 })
            throw new DomainException("Le sexe de l'enseignant ne doit pas dépasser 10 caractères.");
        if (telephone is { Length: > 30 })
            throw new DomainException("Le téléphone de l'enseignant ne doit pas dépasser 30 caractères.");
        if (qualification is { Length: > 100 })
            throw new DomainException("La qualification de l'enseignant ne doit pas dépasser 100 caractères.");
        if (specialite is { Length: > 100 })
            throw new DomainException("La spécialité de l'enseignant ne doit pas dépasser 100 caractères.");
        if (email is { Length: > 150 })
            throw new DomainException("L'email de l'enseignant ne doit pas dépasser 150 caractères.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Prenom = prenom;
        Nom = nom;
        StatutEnseignantId = statutEnseignantId;
        CodeEnseignant = codeEnseignant;
        Sexe = sexe;
        Telephone = telephone;
        Qualification = qualification;
        Specialite = specialite;
        Email = email;
        Actif = true;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Modifie les champs descriptifs d'un enseignant existant. Le
    /// statut Actif ne change pas ici — voir <see cref="Desactiver"/> et
    /// <see cref="Activer"/>, actions dédiées et distinctes d'une simple
    /// modification de profil.</summary>
    public void Modifier(string prenom, string nom, Guid statutEnseignantId, string? sexe, string? telephone, string? qualification, string? specialite, string? email, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(prenom))
            throw new DomainException("Le prénom de l'enseignant est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'enseignant est obligatoire.");
        if (statutEnseignantId == Guid.Empty)
            throw new DomainException("Le statut de l'enseignant est obligatoire.");
        if (email is { Length: > 150 })
            throw new DomainException("L'email de l'enseignant ne doit pas dépasser 150 caractères.");

        Prenom = prenom;
        Nom = nom;
        StatutEnseignantId = statutEnseignantId;
        Sexe = sexe;
        Telephone = telephone;
        Qualification = qualification;
        Specialite = specialite;
        Email = email;
        MarquerModifie(maintenant);
    }

    public void Desactiver(DateTime maintenant)
    {
        Actif = false;
        MarquerModifie(maintenant);
    }

    public void Activer(DateTime maintenant)
    {
        Actif = true;
        MarquerModifie(maintenant);
    }
}
