using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de l'authentification, portée aujourd'hui par
/// <see cref="ServiceAuthentification"/> (appel HTTP réel) — permet de
/// brancher plus tard <c>ServiceAuthLocale</c> (authentification hors ligne
/// contre SQLite, voir la spec de synchronisation) sans changer
/// <see cref="GenieSoft.Client.ViewModels.Auth.ConnexionViewModel"/>. Pas
/// nommée <c>I...Repository</c> : ce n'est pas un CRUD par entité, une seule
/// opération métier.</summary>
public interface IServiceAuthentification
{
    Task SeConnecterAsync(string nomUtilisateur, string motDePasse, CancellationToken ct);
}
