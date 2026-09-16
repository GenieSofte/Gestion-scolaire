using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Commands.PousserChangements;

/// <summary>Route génériquement vers n'importe quelle table listée dans
/// EntitesSynchronisables (voir la feuille de route de synchronisation,
/// étape 5) via IRegistreEntitesSynchronisables — plus de branche par
/// entité.</summary>
public sealed class PousserChangementsHandler
    : IRequestHandler<PousserChangementsCommand, IReadOnlyList<ResultatChangementDto>>
{
    private readonly IRegistreEntitesSynchronisables _registre;
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IJournalConflitRepository _journauxConflit;
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _horloge;

    public PousserChangementsHandler(
        IRegistreEntitesSynchronisables registre,
        IChangementServeurRepository changementsServeur,
        IJournalConflitRepository journauxConflit,
        IUnitOfWork uow,
        IDateTimeProvider horloge)
    {
        _registre = registre;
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
            var typeEntite = EntitesSynchronisables.ObtenirType(changement.NomTable)
                ?? throw new NotSupportedException($"Synchronisation de la table '{changement.NomTable}' non supportée.");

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
                var entiteExistante = await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct);
                if (entiteExistante is null)
                {
                    var nouvelleEntite = FusionChampsHelper.CreerEtAppliquer(
                        typeEntite, changement.EnregistrementId, changement.Champs, changement.HorodatagesChamps);
                    _registre.Ajouter(nouvelleEntite);
                }

                statut = "Applique";
            }
            else
            {
                var entite = await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct)
                    ?? throw new RessourceReferenceeIntrouvableException(changement.NomTable);

                var resultatFusion = FusionChampsHelper.AppliquerChangement(entite, changement.Champs, changement.HorodatagesChamps);

                if (resultatFusion.AUnConflit)
                {
                    var donneesConflit = JsonSerializer.Serialize(resultatFusion.Conflits);
                    var conflit = new JournalConflit(
                        request.EtablissementId, changement.NomTable, changement.EnregistrementId,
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
                request.EtablissementId, changement.NomTable, changement.EnregistrementId, typeOperationJournal,
                changement.IdChangementClient, maintenant));

            resultats.Add(new ResultatChangementDto(changement.IdChangementClient, statut, journalConflitId));
        }

        await _uow.EnregistrerAsync(ct);
        return resultats;
    }
}
