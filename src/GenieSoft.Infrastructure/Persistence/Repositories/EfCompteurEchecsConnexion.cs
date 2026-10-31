using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfCompteurEchecsConnexion : ICompteurEchecsConnexion
{
    private readonly GenieSoftDbContext _contexte;

    public EfCompteurEchecsConnexion(GenieSoftDbContext contexte) => _contexte = contexte;

    // Une seule instruction UPDATE : Postgres sérialise les écritures concurrentes sur la ligne, chaque échec est donc compté.
    // Les expressions de SET lisent toutes les valeurs d'avant la mise à jour.
    public Task EnregistrerEchecAsync(Guid utilisateurId, DateTime maintenant, int seuilTentatives, TimeSpan dureeVerrouillage, CancellationToken ct)
    {
        var finVerrou = maintenant.Add(dureeVerrouillage);
        return _contexte.Utilisateurs
            .Where(u => u.Id == utilisateurId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.TentativesEchec, u =>
                    (u.VerrouilleJusquA != null && u.VerrouilleJusquA <= maintenant ? 0 : u.TentativesEchec) + 1)
                .SetProperty(u => u.VerrouilleJusquA, u =>
                    (u.VerrouilleJusquA != null && u.VerrouilleJusquA <= maintenant ? 0 : u.TentativesEchec) + 1 >= seuilTentatives
                        ? finVerrou
                        : (u.VerrouilleJusquA != null && u.VerrouilleJusquA <= maintenant ? null : u.VerrouilleJusquA))
                .SetProperty(u => u.Version, u => u.Version + 1), ct);
    }
}
