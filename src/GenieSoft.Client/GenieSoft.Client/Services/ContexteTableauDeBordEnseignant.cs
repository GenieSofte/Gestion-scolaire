using GenieSoft.Client.ViewModels.Enseignants;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'enseignant dont on veut afficher le tableau de bord à
/// la prochaine construction de TableauDeBordEnseignantViewModel — même
/// patron que ContexteEmploiDuTempsEnseignant/ContexteFicheEnseignant, lu une
/// seule fois puis remis à null. Porte l'objet <see cref="EnseignantLigne"/>
/// d'origine (pas un tuple Id/Nom reconstruit) : le retour vers la Fiche
/// enseignant doit pouvoir renvoyer ce même objet sans perdre les champs non
/// résumés dans le nom affiché (Sexe/Telephone/Qualification/Specialite/
/// StatutEnseignantId/Actif) — voir EnseignantsFicheViewModel.VoirTableauDeBord
/// et TableauDeBordEnseignantViewModel.VoirFicheEnseignant.</summary>
public static class ContexteTableauDeBordEnseignant
{
    public static EnseignantLigne? Prochain { get; set; }
}
