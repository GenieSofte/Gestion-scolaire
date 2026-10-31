namespace GenieSoft.Client.Data;

/// <summary>AUDIT Y11 : compte connecté sur ce poste, que l'Outbox inscrit sur chaque saisie. Tenu à jour par SessionUtilisateur ; statique
/// comme elle, car chaque opération ouvre son propre contexte.</summary>
public static class AuteurSaisies
{
    public static Guid? UtilisateurId { get; set; }
}
