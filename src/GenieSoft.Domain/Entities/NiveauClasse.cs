using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class NiveauClasse : EntiteEtablissement
{
    public string Nom { get; private set; } = null!;
    public Cycle Cycle { get; private set; }

    /// <summary>Type d'examen national préparé par ce niveau (ex. "3ème" →
    /// Bepc, "Terminale" → Baccalaureat, "CAP 2ème année" → Cap). Null si ce
    /// niveau ne prépare aucun examen national (primaire, 6ème...). C'est ce
    /// champ — paramétrable par établissement, jamais un nom de niveau codé
    /// en dur — qui restreint les classes proposées à la création d'une
    /// session d'examen (voir CreerSessionExamenHandler) : les noms de
    /// niveau sont libres par établissement (Partie 7 de l'étude de
    /// besoins : "paramétrable, pas figé"), donc associer "3ème" = BEPC en
    /// dur dans le code casserait silencieusement pour un établissement qui
    /// nomme ses niveaux autrement.</summary>
    public TypeExamen? TypeExamenAssocie { get; private set; }

    /// <summary>Modèle de bulletin de ce niveau (RAPPORT.md §114.6.1) : identifiant de la FAMILLE du modèle
    /// (<see cref="GabaritBulletin.FamilleId"/>), pour que l'affectation suive ses nouvelles versions. Null = modèle par
    /// défaut de l'établissement.</summary>
    public Guid? ModeleBulletinId { get; private set; }

    private NiveauClasse()
    {
    }

    public NiveauClasse(Guid etablissementId, string nom, Cycle cycle, TypeExamen? typeExamenAssocie = null)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du niveau de classe est obligatoire.");
        Garde.Longueur(nom, 50, "Le nom du niveau de classe");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Nom = nom;
        Cycle = cycle;
        TypeExamenAssocie = typeExamenAssocie;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Renomme le niveau et met à jour l'examen national associé.
    /// Le cycle n'est volontairement pas modifiable ici : le déplacer d'un
    /// cycle à l'autre après coup changerait le sens des classes qui le
    /// référencent déjà — créer un nouveau niveau est le chemin prévu pour
    /// ce cas.</summary>
    public void Modifier(string nom, TypeExamen? typeExamenAssocie, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du niveau de classe est obligatoire.");

        Nom = nom;
        TypeExamenAssocie = typeExamenAssocie;
        MarquerModifie(maintenant);
    }

    /// <summary>Affecte un modèle de bulletin à ce niveau (null = revenir au modèle par défaut).</summary>
    public void AffecterModeleBulletin(Guid? familleModeleId, DateTime maintenant)
    {
        ModeleBulletinId = familleModeleId;
        MarquerModifie(maintenant);
    }
}
