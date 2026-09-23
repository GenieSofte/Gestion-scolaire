using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Tuteur : EntiteEtablissement
{
    public string Prenom { get; private set; } = null!;
    public string Nom { get; private set; } = null!;
    public string? LienParente { get; private set; }
    public string TelephonePrincipal { get; private set; } = null!;
    public string? TelephoneSecondaire { get; private set; }
    public bool EstPayeur { get; private set; }

    private Tuteur()
    {
    }

    public Tuteur(
        Guid etablissementId,
        string prenom,
        string nom,
        string telephonePrincipal,
        string? lienParente = null,
        string? telephoneSecondaire = null,
        bool estPayeur = false)
    {
        if (string.IsNullOrWhiteSpace(prenom))
            throw new DomainException("Le prénom du tuteur est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du tuteur est obligatoire.");
        if (string.IsNullOrWhiteSpace(telephonePrincipal))
            throw new DomainException("Le téléphone principal du tuteur est obligatoire.");
        Garde.Longueur(prenom, 100, "Le prénom du tuteur");
        Garde.Longueur(nom, 100, "Le nom du tuteur");
        Garde.Longueur(lienParente, 50, "Le lien de parenté");
        Garde.Longueur(telephonePrincipal, 20, "Le téléphone principal du tuteur");
        Garde.Longueur(telephoneSecondaire, 20, "Le téléphone secondaire du tuteur");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Prenom = prenom;
        Nom = nom;
        LienParente = lienParente;
        TelephonePrincipal = telephonePrincipal;
        TelephoneSecondaire = telephoneSecondaire;
        EstPayeur = estPayeur;
        DateCreation = DateTime.UtcNow;
    }
}
