using System.Text.Json;

namespace GenieSoft.Domain.Common;

public abstract class EntiteBase
{
    public Guid Id { get; protected set; }
    public DateTime DateCreation { get; protected set; }
    public DateTime? DateModification { get; protected set; }

    public bool EstSupprime { get; protected set; }
    public DateTime? SupprimeLe { get; protected set; }
    public Guid? SupprimeParId { get; protected set; }
    public string HorodatagesChamps { get; protected set; } = "{}";

    protected void MarquerModifie(DateTime maintenant) => DateModification = maintenant;

    public void MarquerSupprime(Guid? supprimePar, DateTime maintenant)
    {
        if (EstSupprime)
        {
            return;
        }

        EstSupprime = true;
        SupprimeLe = maintenant;
        SupprimeParId = supprimePar;
        MarquerModifie(maintenant);
    }

    /// <summary>Annule un archivage (RAPPORT.md §100, Phase 1). Sans effet si l'élément n'est pas archivé. Les propriétés modifiées passent par l'Outbox
    /// comme n'importe quelle modification : la restauration se synchronise vers les autres postes.</summary>
    public void Restaurer(DateTime maintenant)
    {
        if (!EstSupprime)
        {
            return;
        }

        EstSupprime = false;
        SupprimeLe = null;
        SupprimeParId = null;
        MarquerModifie(maintenant);
    }

    public Dictionary<string, DateTime> ObtenirHorodatagesChamps() =>
        JsonSerializer.Deserialize<Dictionary<string, DateTime>>(HorodatagesChamps) ?? new Dictionary<string, DateTime>();

    public void DefinirHorodatagesChamps(Dictionary<string, DateTime> horodatages) =>
        HorodatagesChamps = JsonSerializer.Serialize(horodatages);
}
