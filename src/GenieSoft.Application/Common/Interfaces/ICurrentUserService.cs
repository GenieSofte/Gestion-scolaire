namespace GenieSoft.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UtilisateurId { get; }
    Guid? EtablissementId { get; }
    IReadOnlyList<string> Permissions { get; }
}
