using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Tests;

/// <summary>Dépôt de salaires en mémoire pour les tests des écrans (fiche enseignant, Finances, modales).</summary>
public sealed class FakeSalairesRepository : ISalairesRepository
{
    public List<RemunerationApiDto> Remunerations { get; } = [];
    public List<PayerSalaireApiRequest> Paiements { get; } = [];
    public Exception? Echec { get; set; }
    public int NombreLectures { get; private set; }

    public Task<IReadOnlyList<RemunerationApiDto>> ObtenirRemunerationsAsync(CancellationToken ct)
    {
        NombreLectures++;
        return Task.FromResult<IReadOnlyList<RemunerationApiDto>>(Remunerations.ToList());
    }

    public async Task<RemunerationApiDto?> ObtenirRemunerationAsync(Guid enseignantId, CancellationToken ct) =>
        (await ObtenirRemunerationsAsync(ct)).FirstOrDefault(r => r.EnseignantId == enseignantId);

    public Task DefinirRemunerationAsync(Guid enseignantId, ModeRemuneration mode, decimal montant, CancellationToken ct)
    {
        if (Echec is not null) throw Echec;
        Remunerations.RemoveAll(r => r.EnseignantId == enseignantId);
        Remunerations.Add(new RemunerationApiDto(enseignantId, mode, montant));
        return Task.CompletedTask;
    }

    public Task<Guid> PayerSalaireAsync(PayerSalaireApiRequest requete, CancellationToken ct)
    {
        if (Echec is not null) throw Echec;
        Paiements.Add(requete);
        return Task.FromResult(Guid.NewGuid());
    }
}
