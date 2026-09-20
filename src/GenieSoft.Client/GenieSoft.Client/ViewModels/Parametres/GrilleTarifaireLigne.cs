using System.Collections.Generic;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Projection d'affichage d'une <see cref="GenieSoft.Client.Services.GrilleTarifaireApiDto"/>
/// réelle pour le device-row de l'onglet « Frais de scolarité » (voir
/// ParametresViewModel.ProjeterGrilleTarifaire).</summary>
public sealed record GrilleTarifaireLigne(string Nom, string Secteur, IReadOnlyList<string> TypesEnseignement, string SousTexte);
