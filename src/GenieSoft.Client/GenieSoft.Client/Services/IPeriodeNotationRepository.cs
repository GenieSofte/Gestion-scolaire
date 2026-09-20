using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des périodes de notation (trimestres/semestres), lecture seule — aucun écran ne crée de période dans ce lot.</summary>
public interface IPeriodeNotationRepository
{
    Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct);
}

public sealed record PeriodeNotationApiDto(Guid Id, Guid AnneeScolaireId, string Nom, DateTime DateDebut, DateTime DateFin, bool Cloturee, bool EnCours);
