namespace GenieSoft.Client.Data;

/// <summary>
/// L'Outbox local — une ligne par changement en attente d'envoi au
/// serveur. N'hérite PAS d'EntiteBase : c'est une structure purement
/// locale à ce poste, jamais elle-même synchronisée.
/// </summary>
public sealed class ChangementSortant
{
    public Guid Id { get; private set; }
    public string NomTable { get; private set; } = null!;
    public Guid EnregistrementId { get; private set; }
    public string TypeOperation { get; private set; } = null!;
    public string ChampsJson { get; private set; } = null!;
    public string HorodatagesChampsJson { get; private set; } = null!;
    public DateTime DateEnregistrement { get; private set; }
    public bool EstEnvoye { get; private set; }

    /// <summary>AUDIT Y11 : compte connecté au moment de la saisie. Null : ligne d'avant cette colonne, ou écrite sans session.</summary>
    public Guid? AuteurId { get; private set; }

    private ChangementSortant()
    {
    }

    public ChangementSortant(
        string nomTable, Guid enregistrementId, string typeOperation,
        string champsJson, string horodatagesChampsJson, DateTime dateEnregistrement, Guid? auteurId = null)
    {
        Id = Guid.NewGuid();
        NomTable = nomTable;
        EnregistrementId = enregistrementId;
        TypeOperation = typeOperation;
        ChampsJson = champsJson;
        HorodatagesChampsJson = horodatagesChampsJson;
        DateEnregistrement = dateEnregistrement;
        EstEnvoye = false;
        AuteurId = auteurId;
    }

    public void MarquerEnvoye() => EstEnvoye = true;

    /// <summary>Nombre d'envois rejetés par le serveur pour ce changement.</summary>
    public int NbTentatives { get; private set; }

    public string? DerniereErreur { get; private set; }

    /// <summary>Un changement en quarantaine n'est plus renvoyé automatiquement.</summary>
    public bool EnQuarantaine { get; private set; }

    public DateTime? DateQuarantaine { get; private set; }

    /// <summary>Rejet qui ne dit rien de la donnée (serveur pas encore à jour, jeton d'une autre personne — voir
    /// MotifsRejetSynchronisation) : le motif est gardé pour le diagnostic, sans compter de tentative ni mettre en quarantaine.</summary>
    public void EnregistrerRefusTemporaire(string motif) => DerniereErreur = motif;

    /// <summary>Remet en file une ligne mise en quarantaine pour un rejet temporaire, avant que ce cas soit reconnu (2026-10-27).</summary>
    public void RemettreEnFile()
    {
        NbTentatives = 0;
        EnQuarantaine = false;
        DateQuarantaine = null;
    }

    /// <summary>
    /// Enregistre un rejet ; à <paramref name="maxTentatives"/> tentatives
    /// (ou plus), le changement passe en quarantaine.
    /// </summary>
    public void EnregistrerRejet(string motif, int maxTentatives)
    {
        NbTentatives++;
        DerniereErreur = motif;
        if (NbTentatives >= maxTentatives && !EnQuarantaine)
        {
            EnQuarantaine = true;
            DateQuarantaine = DateTime.UtcNow;
        }
    }
}
