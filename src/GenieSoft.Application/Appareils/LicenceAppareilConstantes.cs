namespace GenieSoft.Application.Appareils;

/// <summary>72 heures : le temps que l'opérateur traite une nouvelle demande sans
/// interrompre un établissement en plein fonctionnement (voir spec, section "Modèle
/// de données"). Utilisée par EnregistrerContactLicenceAppareilHandler.</summary>
public static class LicenceAppareilConstantes
{
    public static readonly TimeSpan DelaiDeGrace = TimeSpan.FromHours(72);
}
