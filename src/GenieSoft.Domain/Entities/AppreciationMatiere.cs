using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

/// <summary>L'appréciation d'un enseignant sur un élève dans sa matière, pour une période (RAPPORT.md §121, lot 4 du §114.9) : une ligne par
/// (élève, matière, période). Elle s'écrit sur le bulletin à la place de l'appréciation suggérée par l'échelle du modèle, qui n'est plus qu'une suggestion.
/// Texte facultatif de 200 caractères au plus ; jamais supprimé : un texte vidé reste une ligne vide (la suggestion reprend alors sa place).</summary>
public sealed class AppreciationMatiere : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid MatiereId { get; private set; }
    public Guid PeriodeId { get; private set; }
    public string Texte { get; private set; } = string.Empty;
    public Guid? AuteurId { get; private set; }

    private AppreciationMatiere()
    {
    }

    public AppreciationMatiere(Guid etablissementId, Guid eleveId, Guid matiereId, Guid periodeId, string? texte, Guid? auteurId)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (matiereId == Guid.Empty)
            throw new DomainException("La matière est obligatoire.");
        if (periodeId == Guid.Empty)
            throw new DomainException("La période est obligatoire.");

        ReglesConseilClasse.ValiderAppreciation(texte).LeverSiInvalide();

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        MatiereId = matiereId;
        PeriodeId = periodeId;
        Texte = TexteNormalise.Nettoyer(texte);
        AuteurId = auteurId;
        DateCreation = DateTime.UtcNow;
    }

    public void Modifier(string? texte, Guid? auteurId, DateTime maintenant)
    {
        ReglesConseilClasse.ValiderAppreciation(texte).LeverSiInvalide();

        Texte = TexteNormalise.Nettoyer(texte);
        AuteurId = auteurId;
        MarquerModifie(maintenant);
    }
}
