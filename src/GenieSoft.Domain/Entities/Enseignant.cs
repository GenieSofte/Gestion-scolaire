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
        string? specialite = null)
    {
        if (string.IsNullOrWhiteSpace(prenom))
            throw new DomainException("Le prénom de l'enseignant est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'enseignant est obligatoire.");
        if (statutEnseignantId == Guid.Empty)
            throw new DomainException("Le statut de l'enseignant est obligatoire.");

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
        Actif = true;
        DateCreation = DateTime.UtcNow;
    }
}
