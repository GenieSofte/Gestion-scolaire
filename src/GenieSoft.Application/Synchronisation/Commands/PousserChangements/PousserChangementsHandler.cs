using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Commands.PousserChangements;

/// <summary>Portée volontairement limitée à la table "eleve" — la
/// généralisation à un routeur par nom de table est le travail de l'étape 6
/// de la feuille de route de synchronisation, pas de cette preuve.</summary>
public sealed class PousserChangementsHandler
    : IRequestHandler<PousserChangementsCommand, IReadOnlyList<ResultatChangementDto>>
{
    private readonly IEleveRepository _eleves;
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IJournalConflitRepository _journauxConflit;
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _horloge;

    public PousserChangementsHandler(
        IEleveRepository eleves,
        IChangementServeurRepository changementsServeur,
        IJournalConflitRepository journauxConflit,
        IUnitOfWork uow,
        IDateTimeProvider horloge)
    {
        _eleves = eleves;
        _changementsServeur = changementsServeur;
        _journauxConflit = journauxConflit;
        _uow = uow;
        _horloge = horloge;
    }

    public async Task<IReadOnlyList<ResultatChangementDto>> Handle(PousserChangementsCommand request, CancellationToken ct)
    {
        var resultats = new List<ResultatChangementDto>();

        foreach (var changement in request.Changements)
        {
            if (changement.NomTable != "eleve")
            {
                throw new NotSupportedException(
                    $"Synchronisation de la table '{changement.NomTable}' non supportée par ce plan (portée : eleve uniquement).");
            }

            if (await _changementsServeur.ExisteAvecIdChangementClientAsync(request.EtablissementId, changement.IdChangementClient, ct))
            {
                resultats.Add(new ResultatChangementDto(changement.IdChangementClient, "Applique", null));
                continue;
            }

            var maintenant = _horloge.Maintenant;
            string statut;
            Guid? journalConflitId = null;

            if (changement.TypeOperation == "Creation")
            {
                var eleveExistant = await _eleves.ObtenirParIdAsync(changement.EnregistrementId, request.EtablissementId, ct);
                if (eleveExistant is null)
                {
                    var nouvelEleve = new Eleve(
                        changement.EnregistrementId,
                        request.EtablissementId,
                        LireChamp<string>(changement, nameof(Eleve.NumeroMatricule)),
                        LireChamp<string>(changement, nameof(Eleve.Prenom)),
                        LireChamp<string>(changement, nameof(Eleve.Nom)),
                        LireChamp<DateTime>(changement, nameof(Eleve.DateNaissance)),
                        LireChamp<Guid>(changement, nameof(Eleve.StatutEleveId)),
                        LireChamp<string?>(changement, nameof(Eleve.Sexe)));
                    _eleves.Ajouter(nouvelEleve);
                    statut = "Applique";
                }
                else
                {
                    statut = "Applique";
                }
            }
            else
            {
                var eleve = await _eleves.ObtenirParIdAsync(changement.EnregistrementId, request.EtablissementId, ct)
                    ?? throw new RessourceReferenceeIntrouvableException("élève");

                var resultatFusion = FusionChampsHelper.AppliquerChangement(eleve, changement.Champs, changement.HorodatagesChamps);

                if (resultatFusion.AUnConflit)
                {
                    var donneesConflit = System.Text.Json.JsonSerializer.Serialize(resultatFusion.Conflits);
                    var conflit = new JournalConflit(
                        request.EtablissementId, "eleve", changement.EnregistrementId,
                        request.AppareilId, null, donneesConflit, maintenant);
                    _journauxConflit.Ajouter(conflit);
                    statut = "Conflit";
                    journalConflitId = conflit.Id;
                }
                else
                {
                    statut = "Fusionne";
                }
            }

            var typeOperationJournal = changement.TypeOperation == "Creation" ? "Creation" : "Modification";
            _changementsServeur.Ajouter(new ChangementServeur(
                request.EtablissementId, "eleve", changement.EnregistrementId, typeOperationJournal,
                changement.IdChangementClient, maintenant));

            resultats.Add(new ResultatChangementDto(changement.IdChangementClient, statut, journalConflitId));
        }

        await _uow.EnregistrerAsync(ct);
        return resultats;
    }

    private static T LireChamp<T>(ChangementEntrantDto changement, string nomChamp)
    {
        if (!changement.Champs.TryGetValue(nomChamp, out var element))
        {
            throw new ErreurValidationException([$"Le champ '{nomChamp}' est requis à la création."]);
        }
        return element.Deserialize<T>()!;
    }
}
