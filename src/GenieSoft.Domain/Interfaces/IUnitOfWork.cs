using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Interfaces;

public interface IUnitOfWork
{
    Task<int> EnregistrerAsync(CancellationToken ct);

    /// <summary>Abandonne les modifications non enregistrées (isolation par élément au push).</summary>
    void AbandonnerChangements();

    /// <summary>Entités dont FusionChampsHelper vient de poser les horodatages par champ,
    /// pour la PROCHAINE sauvegarde — signale à HorodatageChampsInterceptor de ne réhorodater
    /// AUCUN champ pour elles précisément (déjà posés par la fusion), sans toucher au
    /// comportement normal d'une AUTRE entité ajoutée dans la même unité de travail (ex. un
    /// JournalAudit créé en effet de bord par PousserChangementsHandler, qui doit continuer à
    /// recevoir de vrais horodatages). L'appelant la vide (Clear()) une fois la sauvegarde
    /// correspondante terminée. RAPPORT.md §83.</summary>
    ISet<EntiteBase> EntitesSynchroniseesEnCours { get; }
}
