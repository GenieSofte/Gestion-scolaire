using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Etablissement : EntiteBase
{
    public Guid PaysId { get; private set; }
    public string Nom { get; private set; } = null!;
    public Secteur Secteur { get; private set; }
    public string? Ville { get; private set; }
    public string? Region { get; private set; }
    public bool Actif { get; private set; }
    public string? LogoUrl { get; private set; }
    public string? Telephone { get; private set; }
    public string? Email { get; private set; }
    public string? NomSignataire { get; private set; }
    public string? FonctionSignataire { get; private set; }
    public string? NumeroAgrement { get; private set; }
    public int Version { get; private set; }

    private Etablissement()
    {
    }

    public Etablissement(Guid paysId, string nom, Secteur secteur)
    {
        if (paysId == Guid.Empty)
            throw new DomainException("Le pays est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'établissement est obligatoire.");
        Garde.Longueur(nom, 200, "Le nom de l'établissement");

        Id = Guid.NewGuid();
        PaysId = paysId;
        Nom = nom;
        Secteur = secteur;
        Actif = true;
        Version = 1;
        DateCreation = DateTime.UtcNow;
    }

    public void ModifierIdentite(string nom, string? ville, string? region, string? telephone, string? email, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'établissement est obligatoire.");
        Garde.Longueur(nom, 200, "Le nom de l'établissement");
        Garde.Longueur(ville, 100, "La ville");
        Garde.Longueur(region, 100, "La région");
        Garde.Longueur(telephone, 30, "Le téléphone");
        Garde.Longueur(email, 200, "L'e-mail");

        Nom = nom;
        Ville = ville;
        Region = region;
        Telephone = telephone;
        Email = email;
        Version++;
        MarquerModifie(maintenant);
    }
}
