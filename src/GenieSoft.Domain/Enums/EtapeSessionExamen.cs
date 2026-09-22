namespace GenieSoft.Domain.Enums;

/// <summary>Les 4 étapes du cycle de vie d'une session d'examen national
/// (BEPC/Baccalauréat), dans l'ordre où elles se succèdent — voir
/// SessionExamen.Exporter/MarquerConvoques/MarquerResultatsRecus, qui
/// refusent toute transition hors ordre.</summary>
public enum EtapeSessionExamen
{
    ListeConstituee,
    Transmise,
    Convoques,
    ResultatsRecus
}
