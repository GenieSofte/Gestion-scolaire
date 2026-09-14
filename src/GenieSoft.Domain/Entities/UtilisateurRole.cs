using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class UtilisateurRole : EntiteEtablissement
{
    public Guid UtilisateurId { get; private set; }
    public Guid RoleId { get; private set; }
    public bool RolePrincipal { get; private set; }
    public Guid? AttribuePar { get; private set; }

    private UtilisateurRole()
    {
    }

    public UtilisateurRole(Guid etablissementId, Guid utilisateurId, Guid roleId, bool rolePrincipal, Guid? attribuePar)
    {
        if (utilisateurId == Guid.Empty)
            throw new DomainException("L'utilisateur est obligatoire.");
        if (roleId == Guid.Empty)
            throw new DomainException("Le rôle est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        UtilisateurId = utilisateurId;
        RoleId = roleId;
        RolePrincipal = rolePrincipal;
        AttribuePar = attribuePar;
        DateCreation = DateTime.UtcNow;
    }
}
