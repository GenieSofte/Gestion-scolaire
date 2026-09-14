namespace GenieSoft.Domain.Common;

public abstract class EntiteBase
{
    public Guid Id { get; protected set; }
    public DateTime DateCreation { get; protected set; }
    public DateTime? DateModification { get; protected set; }

    protected void MarquerModifie(DateTime maintenant) => DateModification = maintenant;
}
