namespace GenieSoft.Application.Appareils;

/// <summary>72 heures : le temps que l'opérateur traite une nouvelle demande sans
/// interrompre un établissement en plein fonctionnement (voir spec, section "Modèle
/// de données"). Partagée entre ObtenirStatutLicenceAppareilHandler et
/// EnregistrerContactLicenceAppareilHandler — une seule source de vérité pour cette
/// valeur.</summary>
public static class LicenceAppareilConstantes
{
    public static readonly TimeSpan DelaiDeGrace = TimeSpan.FromHours(72);
}
