using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Matiere : EntiteEtablissement
{
    public string Nom { get; private set; } = null!;
    public string? Code { get; private set; }

    /// <summary>Place de la matière sur le bulletin (croissante ; RAPPORT.md §114.6.10).</summary>
    public int OrdreBulletin { get; private set; }

    /// <summary>Groupe facultatif (« Lettres », « Sciences ») pour des sous-totaux sur le bulletin.</summary>
    public string? GroupeBulletin { get; private set; }

    /// <summary>Rôle dans le calcul : normale, conduite, EPS ou facultative.</summary>
    public NatureMatiere Nature { get; private set; }

    public const int LongueurGroupeBulletinMax = 60;

    private Matiere()
    {
    }

    public Matiere(Guid etablissementId, string nom, string? code = null)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la matière est obligatoire.");
        if (nom.Length > 100)
            throw new DomainException("Le nom de la matière ne doit pas dépasser 100 caractères.");
        if (code is { Length: > 30 })
            throw new DomainException("Le code de la matière ne doit pas dépasser 30 caractères.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Nom = nom;
        Code = code;
        DateCreation = DateTime.UtcNow;
    }

    public void Modifier(string nom, string? code, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la matière est obligatoire.");

        Nom = nom;
        Code = code;
        MarquerModifie(maintenant);
    }

    /// <summary>Place, groupe et nature de la matière sur le bulletin.</summary>
    public void DefinirPresentationBulletin(int ordre, string? groupe, NatureMatiere nature, DateTime maintenant)
    {
        if (ordre < 0)
            throw new DomainException("L'ordre de la matière sur le bulletin ne peut pas être négatif.");
        var groupePropre = string.IsNullOrWhiteSpace(groupe) ? null : groupe.Trim();
        if (groupePropre is { Length: > LongueurGroupeBulletinMax })
            throw new DomainException($"Le groupe de la matière ne doit pas dépasser {LongueurGroupeBulletinMax} caractères.");

        OrdreBulletin = ordre;
        GroupeBulletin = groupePropre;
        Nature = nature;
        MarquerModifie(maintenant);
    }
}
