using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture des postes synchronisés de l'établissement
/// (sync hors-ligne), portée aujourd'hui par <see cref="ServiceAppareils"/>
/// (appel HTTP réel). Introduit le 2026-09-21 (refonte Paramètres, onglet
/// Compte et sécurité — remplace la section "Appareils connectés", jusque-là
/// 2 lignes littérales sans rapport avec cette entité) : lecture seule, la
/// création d'un appareil se fait ailleurs (poste qui se synchronise pour la
/// première fois), jamais depuis Paramètres.</summary>
public interface IAppareilRepository
{
    Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct);
}
