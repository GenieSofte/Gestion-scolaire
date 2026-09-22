using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de génération des synthèses de période, portée
/// aujourd'hui par <see cref="ServiceSynthesesPeriode"/> (appel HTTP réel) —
/// préalable obligatoire à la génération des bulletins (voir
/// GenererBulletinsHandler côté serveur, qui refuse sans synthèses
/// existantes).</summary>
public interface ISynthesePeriodeRepository
{
    Task GenererSynthesesAsync(Guid classeId, Guid periodeId, CancellationToken ct);
}
