using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Pays : EntiteBase
{
    public string Code { get; private set; } = null!;
    public string Nom { get; private set; } = null!;
    public string MinistereEducation { get; private set; } = null!;
    public string? MinistereEnseignementProfessionnel { get; private set; }
    public string Devise { get; private set; } = null!;
    public string LangueOfficielle { get; private set; } = null!;
    public string? OrganismeExamens { get; private set; }

    private Pays()
    {
    }

    public Pays(string code, string nom, string ministereEducation, string devise, string langueOfficielle)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code pays est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du pays est obligatoire.");
        if (string.IsNullOrWhiteSpace(ministereEducation))
            throw new DomainException("Le ministère de l'éducation est obligatoire.");
        if (string.IsNullOrWhiteSpace(devise))
            throw new DomainException("La devise est obligatoire.");
        if (string.IsNullOrWhiteSpace(langueOfficielle))
            throw new DomainException("La langue officielle est obligatoire.");

        Id = Guid.NewGuid();
        Code = code;
        Nom = nom;
        MinistereEducation = ministereEducation;
        Devise = devise;
        LangueOfficielle = langueOfficielle;
        DateCreation = DateTime.UtcNow;
    }
}
