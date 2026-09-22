using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Appareil : EntiteEtablissement
{
    public string NomAppareil { get; private set; } = null!;
    public string TypeAppareil { get; private set; } = null!;
    public DateTime? DerniereSync { get; private set; }

    private Appareil()
    {
    }

    public Appareil(Guid etablissementId, string nomAppareil, string typeAppareil)
    {
        if (string.IsNullOrWhiteSpace(nomAppareil))
            throw new DomainException("Le nom de l'appareil est obligatoire.");
        if (string.IsNullOrWhiteSpace(typeAppareil))
            throw new DomainException("Le type d'appareil est obligatoire.");
        Garde.Longueur(nomAppareil, 150, "Le nom de l'appareil");
        Garde.Longueur(typeAppareil, 50, "Le type d'appareil");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NomAppareil = nomAppareil;
        TypeAppareil = typeAppareil;
        DateCreation = DateTime.UtcNow;
    }

    public void MarquerSynchronise(DateTime dateSync, DateTime maintenant)
    {
        DerniereSync = dateSync;
        MarquerModifie(maintenant);
    }
}
