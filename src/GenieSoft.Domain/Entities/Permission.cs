using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Permission : EntiteBase
{
    public string Module { get; private set; } = null!;
    public string Action { get; private set; } = null!;
    public string? Portee { get; private set; }

    public string Code => $"{Module}.{Action}";

    private Permission()
    {
    }

    public Permission(string module, string action, string? portee = null)
    {
        if (string.IsNullOrWhiteSpace(module))
            throw new DomainException("Le module de la permission est obligatoire.");
        if (string.IsNullOrWhiteSpace(action))
            throw new DomainException("L'action de la permission est obligatoire.");
        Garde.Longueur(module, 50, "Le module");
        Garde.Longueur(action, 50, "L'action");
        Garde.Longueur(portee, 50, "La portée");

        Id = Guid.NewGuid();
        Module = module;
        Action = action;
        Portee = portee;
        DateCreation = DateTime.UtcNow;
    }
}
