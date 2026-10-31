namespace GenieSoft.Domain.Interfaces;

/// <summary>
/// AUDIT Z2 : compter l'échec en lisant puis en réécrivant l'entité laissait des essais simultanés se marcher dessus (jeton de
/// concurrence Version) : sur 25 essais en parallèle, un seul était compté. Ce compteur incrémente directement en base, en une
/// seule instruction, et repart de zéro quand le verrouillage précédent a expiré (AUDIT Z3).
/// </summary>
public interface ICompteurEchecsConnexion
{
    Task EnregistrerEchecAsync(Guid utilisateurId, DateTime maintenant, int seuilTentatives, TimeSpan dureeVerrouillage, CancellationToken ct);
}
