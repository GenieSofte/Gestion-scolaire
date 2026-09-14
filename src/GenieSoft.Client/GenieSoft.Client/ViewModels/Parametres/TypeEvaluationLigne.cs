namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Une puce de type d'évaluation (parametres.html:262-273, .chip). Record
/// (comme NoteLigne/VersementLigne) plutôt qu'ObservableObject : contrairement
/// à TrimestreLigne, rien ici ne se modifie après la création — un type
/// ajouté garde son nom et son statut "standard" pour toute sa durée de vie
/// (seul le retrait, qui enlève la ligne entière de
/// <see cref="ParametresViewModel.TypesEvaluation"/>, la fait disparaître).
/// </summary>
/// <param name="Nom">Libellé affiché sur la puce.</param>
/// <param name="EstStandard">Vrai pour les 6 types fournis par GénieSoft
/// (Interrogation, Devoir, Devoir commun, Devoir de maison, Composition,
/// Examen, parametres.html:267-272) : non retirables (IsRemovable="False"
/// côté vue) et seuls à porter un ToolTip (voir <see cref="Tooltip"/>).
/// Faux pour tout type ajouté via AjouterTypeEvaluationCommand.</param>
public sealed record TypeEvaluationLigne(string Nom, bool EstStandard)
{
    /// <summary>title="Type standard, fourni par GénieSoft" (:267), reproduit
    /// en ToolTip.Tip côté vue — présent UNIQUEMENT sur les 6 types standard
    /// (les types ajoutés n'ont aucun attribut title dans la maquette
    /// source) : null désactive tout simplement l'infobulle.</summary>
    public string? Tooltip => EstStandard ? "Type standard, fourni par GénieSoft" : null;
}
