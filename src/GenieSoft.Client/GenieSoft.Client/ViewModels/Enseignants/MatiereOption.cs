using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>
/// Une case du groupe "Matières enseignées" (2026-10-04, multi-sélection —
/// même idiome que RoleOption/EstCoche pour les rôles d'utilisateur). Une
/// matière qu'un enseignant est qualifié/affecté à enseigner, de façon
/// générale, indépendant de toute classe/année scolaire (voir le commentaire
/// de tête d'EnseignantMatiere, Domain).
/// </summary>
public partial class MatiereOption : ObservableObject
{
    public Guid Id { get; }
    public string Nom { get; }

    [ObservableProperty]
    public partial bool EstCoche { get; set; }

    public MatiereOption(Guid id, string nom)
    {
        Id = id;
        Nom = nom;
    }
}
