using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Une classe cochée reçoit le frais ; décochée, elle est une exception (Finances, Travail 2c, §3.1).</summary>
public sealed partial class ClasseCocheFrais(ClasseReglageFrais classe) : ObservableObject
{
    public Guid ClasseId { get; } = classe.ClasseId;

    public string Nom { get; } = classe.Nom;

    public string Niveau { get; } = classe.Niveau;

    [ObservableProperty]
    public partial bool Recoit { get; set; } = !classe.Exclue;
}

/// <summary>Une pastille de la frise : une période et sa date limite pour l'année active. <see cref="DateChoisie"/> suit le calendrier ;
/// <see cref="DateLimite"/> est la date enregistrée.</summary>
public sealed partial class PastilleEcheance(EcheanceReglageFrais echeance, Func<PastilleEcheance, DateTime?, Task> surChoix) : ObservableObject
{
    [ObservableProperty]
    public partial DateTime? DateChoisie { get; set; } = echeance.DateLimite;

    partial void OnDateChoisieChanged(DateTime? value) => _ = surChoix(this, value);

    public Guid PeriodeId { get; } = echeance.PeriodeId;

    public string Periode { get; } = echeance.Periode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateTexte), nameof(ADate))]
    public partial DateTime? DateLimite { get; set; } = echeance.DateLimite;

    public bool ADate => DateLimite is not null;

    public string DateTexte => DateLimite is { } d ? d.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR")) : "Pas de date limite";
}

/// <summary>Finances, Travail 2c : les classes qui reçoivent un type de frais et ses dates limites. Chaque geste s'enregistre aussitôt, avec un message
/// de réussite ou d'échec ; rien de ce qui est déjà facturé ne change.</summary>
public sealed partial class ReglagesTypeFraisViewModel : ModalViewModelBase<bool>
{
    private const string EchecChargement = "Les classes et les dates limites n'ont pas pu être chargées sur ce poste.";
    private const string EchecExclusion = "La classe n'a pas pu être modifiée. Rien n'a été modifié.";
    private const string EchecDate = "La date limite n'a pas pu être enregistrée. Rien n'a été modifié.";

    private readonly IServiceReglagesTypeFrais _service;
    private readonly Guid _typeId;
    private DateTime _debut;
    private DateTime _fin;

    public ReglagesTypeFraisViewModel(IServiceReglagesTypeFrais service, Guid typeId, string nomType, bool modifiable)
    {
        _service = service;
        _typeId = typeId;
        Titre = $"« {nomType} » : classes et dates limites";
        Modifiable = modifiable;
    }

    public string Titre { get; }

    public bool Modifiable { get; }

    public ObservableCollection<ClasseCocheFrais> Classes { get; } = [];

    public ObservableCollection<PastilleEcheance> Echeances { get; } = [];

    [ObservableProperty]
    public partial string Annee { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MessageSucces { get; set; }
    partial void OnMessageSuccesChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }
    partial void OnMessageErreurChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    public string ResumeClasses
    {
        get
        {
            if (Classes.Count == 0) return "Aucune classe : fixez d'abord un tarif pour au moins un niveau, dans la section Tarifs.";
            var exclues = Classes.Count(c => !c.Recoit);
            var total = Classes.Count - exclues;
            return $"S'applique à {total} classe{(total > 1 ? "s" : "")}" + (exclues == 0 ? "." : $", {exclues} exclue{(exclues > 1 ? "s" : "")}.");
        }
    }

    public bool SansEcheance => Echeances.Count == 0;

    public async Task ChargerAsync()
    {
        try
        {
            var reglages = await _service.ChargerAsync(_typeId, CancellationToken.None);
            Classes.Clear();
            Echeances.Clear();
            if (reglages is null)
            {
                MessageErreur = "Aucune année scolaire n'est en cours : créez-la avant de régler ce frais.";
            }
            else
            {
                (Annee, _debut, _fin) = (reglages.Annee, reglages.DebutAnnee.Date, reglages.FinAnnee.Date);
                foreach (var c in reglages.Classes) Classes.Add(new ClasseCocheFrais(c));
                foreach (var e in reglages.Echeances) Echeances.Add(new PastilleEcheance(e, DefinirDateAsync));
            }
        }
        catch (Exception)
        {
            MessageErreur = EchecChargement;
        }

        OnPropertyChanged(nameof(ResumeClasses));
        OnPropertyChanged(nameof(SansEcheance));
    }

    /// <summary>Appelée après le basculement de la case : <see cref="ClasseCocheFrais.Recoit"/> porte déjà le nouvel état.</summary>
    [RelayCommand]
    private async Task BasculerClasseAsync(ClasseCocheFrais? classe)
    {
        if (classe is null) return;
        if (!Modifiable)
        {
            classe.Recoit = !classe.Recoit;
            MessageErreur = GardeDroits.RefusParametrageFrais;
            return;
        }

        await AgirAsync(async () =>
        {
            var factures = await _service.DefinirExclusionAsync(_typeId, classe.ClasseId, !classe.Recoit, CancellationToken.None);
            MessageSucces = !classe.Recoit
                ? $"{classe.Nom} est exclue : ses prochains élèves ne recevront plus ce frais. Les frais déjà facturés restent."
                : $"{classe.Nom} reçoit de nouveau ce frais" + (factures > 0 ? $" : {factures} frais {(factures > 1 ? "ont été facturés" : "a été facturé")}." : ".");
        }, () => classe.Recoit = !classe.Recoit, EchecExclusion);
        OnPropertyChanged(nameof(ResumeClasses));
    }

    /// <summary>Enregistre la date choisie dans le calendrier d'une pastille. Hors de l'année : refus, l'ancienne date revient.</summary>
    public async Task DefinirDateAsync(PastilleEcheance pastille, DateTime? date)
    {
        if (date is not { } jour || jour.Date == pastille.DateLimite?.Date) return;
        var avant = pastille.DateLimite;
        if (!Modifiable || jour.Date < _debut || jour.Date > _fin)
        {
            MessageSucces = null;
            MessageErreur = Modifiable ? "La date limite doit tomber dans l'année scolaire." : GardeDroits.RefusParametrageFrais;
            pastille.DateChoisie = avant;
            return;
        }

        pastille.DateLimite = jour.Date;
        await AgirAsync(async () =>
        {
            await _service.DefinirEcheanceAsync(_typeId, pastille.PeriodeId, jour.Date, CancellationToken.None);
            MessageSucces = $"Date limite de « {pastille.Periode} » : {pastille.DateTexte}. Elle s'applique aux prochains frais ; ceux déjà facturés gardent la leur.";
        }, () => pastille.DateLimite = pastille.DateChoisie = avant, EchecDate);
    }

    private async Task AgirAsync(Func<Task> action, Action annuler, string echec)
    {
        EstEnCours = true;
        MessageSucces = null;
        MessageErreur = null;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            annuler();
            MessageErreur = ex is DomainException or AppelApiEchoueException ? ex.Message : echec;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Fermer()
    {
        if (!EstEnCours) Fermer(true);
    }
}
