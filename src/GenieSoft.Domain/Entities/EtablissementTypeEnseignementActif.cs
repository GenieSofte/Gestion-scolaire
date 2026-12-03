using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Entities;

public sealed class EtablissementTypeEnseignementActif : EntiteEtablissement
{
    public TypeEnseignement TypeEnseignement { get; private set; }
    public DateTime? DateActivation { get; private set; }

    private EtablissementTypeEnseignementActif()
    {
    }

    public EtablissementTypeEnseignementActif(Guid etablissementId, TypeEnseignement typeEnseignement, DateTime? dateActivation = null)
    {
        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        TypeEnseignement = typeEnseignement;
        DateActivation = dateActivation;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Travail 8 : une école est générale OU professionnelle, jamais les deux. Motif du refus, ou null si l'activation est permise.</summary>
    public static string? MotifRefus(IEnumerable<EtablissementTypeEnseignementActif> existants, TypeEnseignement demande, Guid? ignorerId = null)
    {
        var actif = existants.FirstOrDefault(e => !e.EstSupprime && e.Id != ignorerId);
        if (actif is null) return null;
        return actif.TypeEnseignement == demande
            ? $"Votre école est déjà configurée en {Libelle(demande)}."
            : $"Votre école est déjà configurée en {Libelle(actif.TypeEnseignement)}. Une école est soit générale, soit professionnelle, jamais les deux.";
    }

    public static string Libelle(TypeEnseignement type) => type == TypeEnseignement.Professionnel ? "enseignement professionnel" : "enseignement général";
}
