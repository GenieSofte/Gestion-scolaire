namespace GenieSoft.Domain.Interfaces;

public interface IUnitOfWork
{
    Task<int> EnregistrerAsync(CancellationToken ct);

    /// <summary>Abandonne les modifications non enregistrées (isolation par élément au push).</summary>
    void AbandonnerChangements();

    /// <summary>Vrai pendant qu'un changement REÇU par synchronisation est en cours
    /// d'application (FusionChampsHelper) — signale à HorodatageChampsInterceptor de
    /// ne réhorodater aucun champ, déjà posés par la fusion (RAPPORT.md §83, même
    /// principe que GenieSoftLocalDbContext.ApplicationDistanteEnCours côté client).</summary>
    bool ApplicationDistanteEnCours { get; set; }
}
