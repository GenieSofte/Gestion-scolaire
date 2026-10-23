using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Bulletins;

namespace GenieSoft.Client.Tests.Parametres;

/// <summary>Faux dépôts des tests de Paramètres &gt; Académique &gt; Bulletins (RAPPORT.md §119) : les modèles en mémoire, les appels de
/// gestion consignés, un échec simulable.</summary>
internal sealed class FauxGabarits : IGabaritBulletinRepository
{
    public List<GabaritBulletinApiDto> Gabarits { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Task<IReadOnlyList<GabaritBulletinApiDto>> ObtenirGabaritsBulletinAsync(CancellationToken ct) =>
        EchecLecture is { } e
            ? Task.FromException<IReadOnlyList<GabaritBulletinApiDto>>(e)
            : Task.FromResult<IReadOnlyList<GabaritBulletinApiDto>>(Gabarits.ToList());

    public static GabaritBulletinApiDto Fourni(string nom, DefinitionModeleBulletin definition) =>
        new(Guid.NewGuid(), nom, null, null, null, ParDefaut: false, Systeme: true, EtablissementId: null, ValidationAvantPublication: false,
            Definition: definition.Serialiser());

    public static GabaritBulletinApiDto Propre(string nom, DefinitionModeleBulletin definition, bool parDefaut = false, int version = 1, Guid? famille = null, bool archive = false) =>
        new(Guid.NewGuid(), nom, null, null, null, parDefaut, Systeme: false, Guid.NewGuid(), ValidationAvantPublication: false,
            Definition: definition.Serialiser(), Version: version, FamilleId: famille, Archive: archive);
}

internal sealed class FauxModelesBulletin : IModelesBulletinRepository
{
    public List<(Guid Source, string Nom)> Duplications { get; } = [];

    public List<(Guid Id, string Nom, DefinitionModeleBulletin Definition)> Modifications { get; } = [];

    public List<Guid> ParDefaut { get; } = [];

    public List<Guid> Archives { get; } = [];

    public List<(Guid Niveau, Guid? Famille)> Affectations { get; } = [];

    /// <summary>Si renseigné, toute opération lève cette exception.</summary>
    public Exception? Echec { get; set; }

    public Task<Guid> DupliquerAsync(Guid gabaritId, string nom, CancellationToken ct)
    {
        if (Echec is { } e) return Task.FromException<Guid>(e);
        Duplications.Add((gabaritId, nom));
        return Task.FromResult(Guid.NewGuid());
    }

    public Task<Guid> ModifierAsync(Guid gabaritId, string nom, DefinitionModeleBulletin definition, CancellationToken ct)
    {
        if (Echec is { } e) return Task.FromException<Guid>(e);
        Modifications.Add((gabaritId, nom, definition));
        return Task.FromResult(gabaritId);
    }

    public Task DefinirParDefautAsync(Guid gabaritId, CancellationToken ct)
    {
        if (Echec is { } e) return Task.FromException(e);
        ParDefaut.Add(gabaritId);
        return Task.CompletedTask;
    }

    public Task ArchiverAsync(Guid gabaritId, CancellationToken ct)
    {
        if (Echec is { } e) return Task.FromException(e);
        Archives.Add(gabaritId);
        return Task.CompletedTask;
    }

    public Task AffecterAuNiveauAsync(Guid niveauClasseId, Guid? familleId, CancellationToken ct)
    {
        if (Echec is { } e) return Task.FromException(e);
        Affectations.Add((niveauClasseId, familleId));
        return Task.CompletedTask;
    }
}
