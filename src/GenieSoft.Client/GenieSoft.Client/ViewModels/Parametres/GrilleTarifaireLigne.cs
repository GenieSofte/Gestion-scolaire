using System;
using System.Collections.Generic;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Projection d'affichage d'une <see cref="GenieSoft.Client.Services.GrilleTarifaireApiDto"/>
/// réelle pour le device-row de l'onglet « Frais de scolarité » (voir
/// ParametresViewModel.ProjeterGrilleTarifaire). Id/Montant ajoutés le
/// 2026-09-21 (refonte Paramètres) : nécessaires pour rouvrir la grille
/// d'origine depuis le menu "…" (Modifier/Archiver), la projection seule
/// n'y suffisait pas.</summary>
public sealed record GrilleTarifaireLigne(
    Guid Id, string Nom, string Secteur, IReadOnlyList<string> TypesEnseignement, string? NiveauNom, string SousTexte, decimal Montant);
