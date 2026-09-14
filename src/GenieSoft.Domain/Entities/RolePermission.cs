using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class RolePermission : EntiteBase
{
    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private RolePermission()
    {
    }

    public RolePermission(Guid roleId, Guid permissionId, Guid? etablissementId)
    {
        if (roleId == Guid.Empty)
            throw new DomainException("Le rôle est obligatoire.");
        if (permissionId == Guid.Empty)
            throw new DomainException("La permission est obligatoire.");

        Id = Guid.NewGuid();
        RoleId = roleId;
        PermissionId = permissionId;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
