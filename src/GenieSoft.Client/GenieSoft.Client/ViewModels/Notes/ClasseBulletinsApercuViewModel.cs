using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Une ligne de la modale "Bulletins de la classe" — un élève et
/// son bulletin réel (statut, moyenne générale).</summary>
public sealed record EleveBulletinLigne(Guid BulletinId, Guid EleveId, string Nom, string Initiales, string MoyenneAffichee, string StatutLibelle);

/// <summary>
/// Modale "Bulletins de [classe]" (2026-09-20) — ouverte depuis "Voir" du
/// tableau "Génération par classe" (onglet Bulletins) : liste les élèves de
/// la classe avec leur bulletin réel pour la période sélectionnée, et permet
/// d'en ouvrir un ("Voir le bulletin complet", jusqu'ici seulement prévu
/// dans un commentaire de MainViewModel — "câblé plus tard").
///
/// Fermer((bulletinId, eleveId)) transmet l'élève choisi à
/// NotesViewModel.VoirBulletinsClasseAsync, qui pose ContexteBulletin.Prochain
/// et demande la navigation ; Fermer(null) est une simple fermeture.
/// </summary>
public sealed partial class ClasseBulletinsApercuViewModel : ModalViewModelBase<(Guid BulletinId, Guid EleveId)?>
{
    public string NomClasse { get; }

    public ObservableCollection<EleveBulletinLigne> Lignes { get; } = [];

    public ClasseBulletinsApercuViewModel(string nomClasse, IReadOnlyList<BulletinApiDto> bulletins, IReadOnlyDictionary<Guid, EleveApiDto> elevesParId,
        IReadOnlyDictionary<Guid, string>? classesActuelles = null)
    {
        NomClasse = nomClasse;

        // Une ligne par élève : la DERNIÈRE version de son bulletin (une régénération ajoute une version, elle ne
        // remplace pas l'ancienne), triée par nom — c'est aussi l'ordre de « précédent / suivant » sur le bulletin et
        // celui des pages d'un export de la classe (RAPPORT.md §117).
        foreach (var bulletin in ServiceDocumentsBulletin.DernieresVersions(bulletins, elevesParId))
        {
            var eleve = elevesParId[bulletin.EleveId];
            var moyenne = bulletin.Synthese?.MoyenneGenerale;
            Lignes.Add(new EleveBulletinLigne(
                bulletin.Id, bulletin.EleveId,
                classesActuelles?.GetValueOrDefault(bulletin.EleveId) is { } nouvelle ? $"{eleve.Prenom} {eleve.Nom} (passé en {nouvelle})" : $"{eleve.Prenom} {eleve.Nom}",
                CalculerInitiales(eleve.Prenom, eleve.Nom),
                moyenne is { } m ? $"{m.ToString("F2", CultureInfo.InvariantCulture).Replace('.', ',')} / 20" : "—",
                LibelleStatut(bulletin.Statut)));
        }
    }

    private static string LibelleStatut(StatutBulletinApi statut) => statut switch
    {
        StatutBulletinApi.Publie => "Publié",
        StatutBulletinApi.Corrige => "Corrigé",
        _ => "Généré",
    };

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    [RelayCommand]
    private void VoirBulletin(EleveBulletinLigne ligne) => Fermer((ligne.BulletinId, ligne.EleveId));

    [RelayCommand]
    private void Annuler() => Fermer(null);
}
