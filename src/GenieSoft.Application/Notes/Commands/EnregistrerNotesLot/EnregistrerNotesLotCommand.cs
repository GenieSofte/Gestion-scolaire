using MediatR;

namespace GenieSoft.Application.Notes.Commands.EnregistrerNotesLot;

public sealed record NoteLotItem(Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);

/// <summary>Enregistre plusieurs notes en une seule transaction — la grille de
/// saisie (NotesView) édite typiquement 30 à 40 notes à la fois ; un appel Api
/// par cellule serait absurde. Crée une <c>Note</c> pour chaque couple
/// (évaluation, élève) qui n'en a pas encore, modifie celles qui existent
/// déjà (avec le même journal d'audit qu'une modification individuelle).</summary>
public sealed record EnregistrerNotesLotCommand(Guid EtablissementId, IReadOnlyList<NoteLotItem> Notes, Guid EnregistrePar) : IRequest<Unit>;
