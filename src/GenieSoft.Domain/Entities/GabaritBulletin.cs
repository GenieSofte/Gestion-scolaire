using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class GabaritBulletin : EntiteBase, IEntiteHybrideEtablissement
{
    public string Nom { get; private set; } = null!;
    public string? EnteteHtml { get; private set; }
    public string? PiedPageHtml { get; private set; }
    public string? ConfigurationMisePage { get; private set; }
    public bool ParDefaut { get; private set; }
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }
    public bool ValidationAvantPublication { get; private set; }

    private GabaritBulletin()
    {
    }

    public GabaritBulletin(
        string nom, string? enteteHtml, string? piedPageHtml, string? configurationMisePage,
        bool parDefaut, bool systeme, Guid? etablissementId, bool validationAvantPublication)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du gabarit est obligatoire.");
        Garde.Longueur(nom, 150, "Le nom du gabarit");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un gabarit système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un gabarit personnalisé doit appartenir à un établissement.");

        Id = Guid.NewGuid();
        Nom = nom;
        EnteteHtml = enteteHtml;
        PiedPageHtml = piedPageHtml;
        ConfigurationMisePage = configurationMisePage;
        ParDefaut = parDefaut;
        Systeme = systeme;
        EtablissementId = etablissementId;
        ValidationAvantPublication = validationAvantPublication;
        DateCreation = DateTime.UtcNow;
    }
}
