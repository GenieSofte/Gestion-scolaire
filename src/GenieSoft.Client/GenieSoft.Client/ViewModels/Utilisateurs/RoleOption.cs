using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Utilisateurs;

/// <summary>
/// Une case du groupe "Rôles" du formulaire de création (utilisateurs-nouveau.html:
/// 125-137, role-checkbox). <see cref="Libelle"/> reprend le LIBELLÉ AFFICHÉ
/// du HTML (le &lt;span class="text-small"&gt; à côté de la case), pas la
/// valeur de l'attribut value="" — les deux diffèrent souvent (ex. libellé
/// "Directeur / Proviseur / Censeur" pour value="Directeur") : brief D4,
/// Écran 3. UtilisateursNouveauViewModel n'a besoin que du libellé (jamais
/// soumis à un backend réel dans cette tâche), donc Libelle sert aussi de
/// clé d'identité pour la synchronisation du rôle principal.
/// </summary>
public partial class RoleOption : ObservableObject
{
    public string Libelle { get; }

    [ObservableProperty]
    public partial bool EstCoche { get; set; }

    public RoleOption(string libelle) => Libelle = libelle;
}
