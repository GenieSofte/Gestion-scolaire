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

    private ChangementSortant()
    {
    }

    public ChangementSortant(
        string nomTable, Guid enregistrementId, string typeOperation,
        string champsJson, string horodatagesChampsJson, DateTime dateEnregistrement)
    {
        Id = Guid.NewGuid();
        NomTable = nomTable;
        EnregistrementId = enregistrementId;
        TypeOperation = typeOperation;
        ChampsJson = champsJson;
        HorodatagesChampsJson = horodatagesChampsJson;
        DateEnregistrement = dateEnregistrement;
        EstEnvoye = false;
    }

    public void MarquerEnvoye() => EstEnvoye = true;
}
