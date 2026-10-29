using System;
using System.Collections.Generic;

namespace GenieSoft.Client.Services;

/// <summary>
/// Permission exigée par chaque écran (RAPPORT.md §148), pour tous les rôles, rôles personnalisés compris : un écran s'ouvre si le compte
/// possède AU MOINS UNE des permissions listées. Appliquée au menu ET à toute navigation (menu, lien, recherche).
/// Un écran absent de cette table est FERMÉ : un écran ajouté plus tard doit y être déclaré pour s'ouvrir.
/// </summary>
public static class AccesEcrans
{
    private static readonly string[] Libre = [];

    private static readonly Dictionary<string, string[]> PermissionsParEcran = new()
    {
        // Ouverts à tout compte connecté : le contenu s'adapte lui-même aux droits.
        ["tableau-de-bord"] = Libre,
        ["statistiques"] = Libre,
        ["parametres"] = Libre,
        ["anomalies-synchronisation"] = Libre,

        ["eleves"] = ["eleve.consulter"],
        ["eleves-fiche"] = ["eleve.consulter"],
        ["eleves-verifier-carte"] = ["eleve.consulter"],
        ["eleves-nouveau"] = ["eleve.creer"],
        ["eleves-inscription"] = ["inscription.creer"],
        ["eleves-carte-scolaire"] = ["carte_scolaire.emettre"],
        ["eleves-cartes-classe"] = ["carte_scolaire.emettre"],
        ["eleves-certificat"] = ["document_genere.creer"],
        ["eleves-portail-eleve"] = ["note.consulter"],
        ["eleves-portail-parent"] = ["note.consulter"],

        ["enseignants"] = ["enseignant.consulter"],
        ["enseignants-fiche"] = ["enseignant.consulter"],
        ["enseignants-nouveau"] = ["enseignant.creer"],
        ["enseignants-tableau-de-bord"] = ["affectation_enseignant.consulter"],
        ["enseignants-emploi-du-temps"] = ["creneau_edt.consulter"],

        ["classes"] = ["classe.consulter"],
        ["classes-fiche"] = ["classe.consulter"],
        ["classes-nouveau"] = ["classe.creer"],
        ["classes-emploi-du-temps"] = ["creneau_edt.consulter"],
        ["emploi-du-temps"] = ["creneau_edt.consulter"],

        ["stages"] = ["stage.consulter"],
        ["matieres"] = ["matiere.consulter"],
        ["matieres-fiche"] = ["matiere.consulter"],
        ["matieres-nouveau"] = ["matiere.creer"],
        ["notes"] = ["note.consulter", "evaluation.consulter"],
        ["bulletin"] = ["bulletin.consulter"],
        ["presences"] = ["presence.consulter"],
        ["examens"] = ["session_examen.consulter"],

        ["finances"] = ["paiement.consulter", "depense.consulter"],
        ["recu"] = ["recu.consulter"],
        ["documents"] = ["document_genere.consulter", "document_eleve.consulter"],

        ["utilisateurs"] = ["utilisateur.consulter"],
        ["utilisateurs-fiche"] = ["utilisateur.consulter"],
        ["utilisateurs-nouveau"] = ["utilisateur.creer"],
        ["journal-audit"] = ["journal_audit.consulter"],

        // Écrans de session.
        ["premiere-connexion"] = Libre,
        ["connexion"] = Libre,
        ["mot-de-passe-oublie"] = Libre,
        ["appareil-bloque"] = Libre,
        ["etablissement-suspendu"] = Libre,
        ["deconnexion"] = Libre,
    };

    public const string MessageRefus =
        "Cette partie ne fait pas partie de votre accès. Si vous en avez besoin, demandez à la direction de revoir vos droits.";

    public static bool EstAutorisee(string cle) =>
        PermissionsParEcran.TryGetValue(cle, out var exigees) && (exigees.Length == 0 || GardeDroits.AutoriseUnDe(exigees));

    /// <summary>Écrans connus de la table (pour le test qui vérifie que chaque route y est déclarée).</summary>
    public static IReadOnlyCollection<string> Ecrans => PermissionsParEcran.Keys;
}
