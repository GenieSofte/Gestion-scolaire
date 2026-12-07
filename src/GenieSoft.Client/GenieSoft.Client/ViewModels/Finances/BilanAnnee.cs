using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Travail 7b : ce que l'école doit encaisser sur l'année, tous élèves confondus. Même calcul par élève que la liste et la fiche
/// (<see cref="SituationPaiement.Totaux"/>). Le payé en trop d'un élève est un crédit, pas de l'encaissé sur le dû : ainsi
/// Encaissé + Reste = Global, au franc près.</summary>
public sealed record BilanAnnee(decimal Global, decimal Encaisse, decimal Reste, decimal EnRetard, decimal Reductions, decimal Credit, int NombreEleves, int NombreFrais,
    decimal Exonerations = 0m, int ElevesReduits = 0, int ElevesExoneres = 0)
{
    public static BilanAnnee Calculer(IEnumerable<EcheancierApiDto> frais, DateTime aujourdHui)
    {
        decimal global = 0, encaisse = 0, reste = 0, retard = 0, reductions = 0, credit = 0;
        int eleves = 0, nombre = 0, elevesReduits = 0, elevesExoneres = 0;
        decimal exonerations = 0;
        foreach (var groupe in frais.GroupBy(f => f.EleveId))
        {
            var (du, paye, resteEleve) = SituationPaiement.Totaux(groupe.Select(f => (f.NetDu, f.MontantPaye)));
            global += du;
            reste += resteEleve;
            encaisse += du - resteEleve;
            credit += Math.Max(0m, paye - du);
            // Le retard d'un élève ne dépasse jamais ce qu'il doit encore (un trop-payé sur un frais couvre l'autre).
            retard += Math.Min(resteEleve, groupe.Where(f => SituationPaiement.EstEnRetard(f.NetDu - f.MontantPaye, f.Echeance, aujourdHui))
                .Sum(f => f.NetDu - f.MontantPaye));
            // Réduction d'un frais actif seulement : un frais annulé ou exonéré ne doit plus rien.
            var reductionsEleve = groupe.Where(f => f.Etat == EtatEcheancier.Actif).Sum(f => f.MontantReduction);
            reductions += reductionsEleve;
            if (reductionsEleve > 0) elevesReduits++;
            // Travail 17a : ce que l'école renonce à encaisser ; le déjà payé avant l'exonération est compté en crédit, pas ici.
            var exonereEleve = groupe.Where(f => f.Etat == EtatEcheancier.Exonere).Sum(f => Math.Max(0m, f.MontantTotal - f.MontantReduction - f.MontantPaye));
            exonerations += exonereEleve;
            if (groupe.Any(f => f.Etat == EtatEcheancier.Exonere)) elevesExoneres++;
            eleves++;
            nombre += groupe.Count();
        }

        return new BilanAnnee(global, encaisse, reste, retard, reductions, credit, eleves, nombre, exonerations, elevesReduits, elevesExoneres);
    }

    public double Pourcentage => Global > 0 ? (double)(Encaisse / Global * 100m) : 0;
    public string TextePourcentage => $"{Math.Floor(Pourcentage).ToString(CultureInfo.InvariantCulture)} % encaissé";
    public string TexteGlobal => $"{Fcfa(Global)} FCFA";
    public string TexteEncaisse => $"{Fcfa(Encaisse)} FCFA";
    public string TexteReste => $"{Fcfa(Reste)} FCFA";
    public string TexteRetard => $"{Fcfa(EnRetard)} FCFA";
    public string TexteReductions => $"{Fcfa(Reductions)} FCFA";
    public string TexteCredit => $"{Fcfa(Credit)} FCFA";
    public bool ACredit => Credit > 0;
    public decimal Accorde => Reductions + Exonerations;
    public bool AAccorde => Accorde > 0;
    public bool AReductions => Reductions > 0;
    public bool AExonerations => Exonerations > 0;
    public string TexteAccorde => $"{Fcfa(Accorde)} FCFA";
    public string TexteReductionsDetail => $"{Fcfa(Reductions)} FCFA · {ElevesReduits} élève{(ElevesReduits > 1 ? "s" : "")}";
    public string TexteExonerationsDetail => $"{Fcfa(Exonerations)} FCFA · {ElevesExoneres} élève{(ElevesExoneres > 1 ? "s" : "")}";
    public string TexteEffectif => NombreFrais == 0
        ? "Aucun frais pour cette année"
        : $"{NombreEleves} élève{(NombreEleves > 1 ? "s" : "")} · {NombreFrais} frais";

    private static string Fcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
}
