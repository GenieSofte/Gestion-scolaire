using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Tests.Common;

/// <summary>Double minimal d'EntiteBase, réservé aux tests de ce dossier —
/// EntiteBase est abstraite, ce double permet d'exercer son comportement
/// (y compris la fusion par réflexion de FusionChampsHelper, qui a besoin
/// de propriétés publiques nommées) sans dépendre d'une entité métier
/// réelle.</summary>
public sealed class EntiteDeTest : EntiteBase
{
    public string Nom { get; private set; } = string.Empty;
    public int Quantite { get; private set; }

    public EntiteDeTest() => Id = Guid.NewGuid();

    public EntiteDeTest(string nom, int quantite)
    {
        Id = Guid.NewGuid();
        Nom = nom;
        Quantite = quantite;
        DateCreation = DateTime.UtcNow;
    }

    public void Modifier(DateTime maintenant) => MarquerModifie(maintenant);
    public void DefinirNom(string nom) => Nom = nom;
    public void DefinirQuantite(int quantite) => Quantite = quantite;
}
