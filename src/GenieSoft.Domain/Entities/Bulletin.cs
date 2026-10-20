using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Bulletin : EntiteEtablissement
{
    public Guid InscriptionId { get; private set; }
    public Guid PeriodeId { get; private set; }
    public Guid EleveId { get; private set; }
    public Guid ClasseId { get; private set; }
    public int Version { get; private set; }
    public StatutBulletin Statut { get; private set; }
    public string? CheminFichier { get; private set; }
    public Guid? GenerePar { get; private set; }

    /// <summary>Gabarit effectivement utilisé pour générer ce bulletin (Point 2 de l'audit,
    /// rendu piloté par gabarit) — nullable pour rester compatible avec tout bulletin déjà
    /// généré avant l'introduction de ce champ. <see cref="GenererBulletinsHandler"/> le
    /// renseigne toujours désormais (le gabarit est obligatoire à la génération, voir ce
    /// handler) ; seul un bulletin historique peut légitimement l'avoir à null.</summary>
    public Guid? GabaritBulletinId { get; private set; }

    private Bulletin()
    {
    }

    public Bulletin(
        Guid etablissementId, Guid inscriptionId, Guid periodeId, Guid eleveId, Guid classeId,
        int version, StatutBulletin statutInitial, Guid? generePar, Guid? gabaritBulletinId = null)
    {
        if (inscriptionId == Guid.Empty)
            throw new DomainException("L'inscription est obligatoire.");
        if (periodeId == Guid.Empty)
            throw new DomainException("La période de notation est obligatoire.");
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");
        if (version < 1)
            throw new DomainException("La version doit être strictement positive.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        InscriptionId = inscriptionId;
        PeriodeId = periodeId;
        EleveId = eleveId;
        ClasseId = classeId;
        Version = version;
        Statut = statutInitial;
        GenerePar = generePar;
        GabaritBulletinId = gabaritBulletinId;
        DateCreation = DateTime.UtcNow;
    }

    public void Publier(DateTime maintenant)
    {
        if (Statut == StatutBulletin.Publie)
            throw new DomainException("Ce bulletin est déjà publié.");

        Statut = StatutBulletin.Publie;
        MarquerModifie(maintenant);
    }
}
