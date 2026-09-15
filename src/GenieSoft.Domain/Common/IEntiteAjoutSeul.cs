namespace GenieSoft.Domain.Common;

/// <summary>
/// Marqueur des entités "insertion seule" (ex. Paiement, Note, Presence,
/// IncidentDisciplinaire, JournalAudit) : jamais fusionnées, jamais
/// écrasées à la synchronisation — un changement entrant sur une telle
/// entité est toujours une nouvelle insertion, jamais un passage par
/// FusionChampsHelper. Aucune entité n'implémente encore cette interface à
/// ce stade (portée limitée à Eleve, qui N'EST PAS insertion-seule) —
/// l'assignation aux entités réellement concernées est différée à la
/// généralisation (étape 6 de la feuille de route de synchronisation).
/// </summary>
public interface IEntiteAjoutSeul
{
}
