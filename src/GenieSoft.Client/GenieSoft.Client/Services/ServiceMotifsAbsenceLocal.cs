using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IMotifAbsenceRepository, en remplacement de
/// ServiceMotifsAbsence (HTTP). MotifAbsence était déjà synchronisé vers la base locale
/// (EntitesSynchronisables) ; seule cette lecture manquait — sans elle, l'écran Présences
/// échouait entièrement hors ligne (voir RAPPORT.md §58).</summary>
public sealed class ServiceMotifsAbsenceLocal : IMotifAbsenceRepository
{
    public async Task<IReadOnlyList<MotifAbsenceApiDto>> ObtenirMotifsAbsenceAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalMotifAbsenceRepository(contexte);
        var motifs = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return motifs.Select(m => new MotifAbsenceApiDto(m.Id, m.Code, m.Libelle, m.Systeme, m.EtablissementId)).ToList();
    }
}
