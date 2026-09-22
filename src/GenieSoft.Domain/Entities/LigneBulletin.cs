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
        Garde.Longueur(nomMatiere, 150, "Le nom de la matière");
        Garde.Longueur(nomEnseignant, 200, "Le nom de l'enseignant");
        if (coefficient.HasValue)
            Garde.Montant(coefficient.Value, 5, 2, "Le coefficient");
        if (moyenneEleve.HasValue)
            Garde.Montant(moyenneEleve.Value, 5, 2, "La moyenne de l'élève");
        if (moyenneClasse.HasValue)
            Garde.Montant(moyenneClasse.Value, 5, 2, "La moyenne de la classe");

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
