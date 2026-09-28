using System;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre VoirPortailEleve/VoirPortailParent, ajoutées le
/// 2026-09-24 — même patron que VoirCarteScolaire/VoirCertificat
/// (ElevesFicheViewModel). Utilise le constructeur parameterless
/// (ElevesFicheViewModel()) : SessionUtilisateur n'est pas ouverte dans ce
/// fichier, donc ChargerAsync court-circuite avant tout appel réseau réel
/// (même convention que ContexteFicheEleveTests.cs). [AvaloniaFact] depuis
/// le recâblage DI du 2026-09-28 : ce constructeur résout désormais
/// certaines dépendances via ConteneurApplication.Fournisseur, qui n'est
/// initialisé que par le bootstrap Avalonia headless.</summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesFicheViewModelPortailsTests
{
    [AvaloniaFact]
    public void VoirPortailElevePoseLeContextePortailEtDemandeLaNavigation()
    {
        ContexteFicheEleve.Prochain = null;
        ContextePortailEleve.Prochain = null;
        try
        {
            var ligneOrigine = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0042", actif: true);
            ContexteFicheEleve.Prochain = ligneOrigine;
            var fiche = new ElevesFicheViewModel();
            string? ecranDemande = null;
            fiche.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            fiche.VoirPortailEleveCommand.Execute(null);

            // Même référence transmise, jamais reconstruite (leçon C2 de la
            // revue finale du Tableau de bord Enseignant).
            Assert.Same(ligneOrigine, ContextePortailEleve.Prochain);
            Assert.Equal("eleves-portail-eleve", ecranDemande);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            ContextePortailEleve.Prochain = null;
        }
    }

    [AvaloniaFact]
    public void VoirPortailParentPoseLeContextePortailEtDemandeLaNavigation()
    {
        ContexteFicheEleve.Prochain = null;
        ContextePortailEleve.Prochain = null;
        try
        {
            var ligneOrigine = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0042", actif: true);
            ContexteFicheEleve.Prochain = ligneOrigine;
            var fiche = new ElevesFicheViewModel();
            string? ecranDemande = null;
            fiche.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            fiche.VoirPortailParentCommand.Execute(null);

            Assert.Same(ligneOrigine, ContextePortailEleve.Prochain);
            Assert.Equal("eleves-portail-parent", ecranDemande);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            ContextePortailEleve.Prochain = null;
        }
    }
}
