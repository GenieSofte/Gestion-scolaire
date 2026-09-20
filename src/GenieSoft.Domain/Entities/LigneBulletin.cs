using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class LigneBulletin : EntiteEtablissement
{
    public Guid BulletinId { get; private set; }
    public Guid? MatiereId { get; private set; }
    public string NomMatiere { get; private set; } = null!;
    public decimal? Coefficient { get; private set; }
    public string? NomEnseignant { get; private set; }
    public decimal? MoyenneEleve { get; private set; }
    public decimal? MoyenneClasse { get; private set; }
    public int? RangMatiere { get; private set; }
    public string? Appreciation { get; private set; }

    private LigneBulletin()
    {
    }

    public LigneBulletin(
        Guid etablissementId, Guid bulletinId, Guid? matiereId, string nomMatiere, decimal? coefficient,
        string? nomEnseignant, decimal? moyenneEleve, decimal? moyenneClasse, int? rangMatiere, string? appreciation = null)
    {
        if (bulletinId == Guid.Empty)
            throw new DomainException("Le bulletin est obligatoire.");
        if (string.IsNullOrWhiteSpace(nomMatiere))
            throw new DomainException("Le nom de la matière est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        BulletinId = bulletinId;
        MatiereId = matiereId;
        NomMatiere = nomMatiere;
        Coefficient = coefficient;
        NomEnseignant = nomEnseignant;
        MoyenneEleve = moyenneEleve;
        MoyenneClasse = moyenneClasse;
        RangMatiere = rangMatiere;
        Appreciation = appreciation;
        DateCreation = DateTime.UtcNow;
    }
}
