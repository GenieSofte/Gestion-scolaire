using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Section « Types d'évaluation » de Paramètres &gt; Académique (RAPPORT.md §96, Phase 1) : types système verrouillés, code
/// proposé d'après le libellé puis immuable, unicité y compris face aux codes réservés, archivage refusé chiffres à l'appui.</summary>
[Collection("État applicatif statique séquentiel")]
public class TypesEvaluationViewModelTests : IDisposable
{
    public TypesEvaluationViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly TypeEvaluationApiDto Examen = new(Guid.NewGuid(), "EXAMEN", "Examen", Systeme: true);
    private static readonly TypeEvaluationApiDto Devoir = new(Guid.NewGuid(), "DEVOIR", "Devoir", Systeme: true);

    private static async Task<(TypesEvaluationViewModel Vm, FauxTypesEvaluation Types, FauxDependants Dependants, FauxServiceModal Modal)> CreerAsync(
        Action<FauxTypesEvaluation>? preparer = null)
    {
        var types = new FauxTypesEvaluation();
        types.Types.Add(Examen);
        types.Types.Add(Devoir);
        preparer?.Invoke(types);
        var dependants = new FauxDependants();
        var modal = new FauxServiceModal();
        var vm = new TypesEvaluationViewModel(types, dependants, modal);
        await vm.ChargerAsync();
        return (vm, types, dependants, modal);
    }

    [Fact]
    public async Task Les_types_systeme_passent_en_premier_et_portent_leur_origine()
    {
        var (vm, _, _, _) = await CreerAsync(t => t.Types.Add(new TypeEvaluationApiDto(Guid.NewGuid(), "TP", "Travaux pratiques", false)));

        Assert.Equal(["Devoir", "Examen", "Travaux pratiques"], vm.Types.Select(t => t.Libelle));
        Assert.True(vm.Types[0].EstSysteme);
        Assert.Equal("Fourni par GénieSchool", vm.Types[0].OrigineTexte);
        Assert.Equal("Propre à votre établissement", vm.Types[2].OrigineTexte);
        Assert.True(vm.Types[2].EstPersonnalise);
    }

    [Fact]
    public async Task Le_code_se_propose_d_apres_le_libelle_tant_que_l_utilisateur_n_a_pas_tape_le_sien()
    {
        var (vm, _, _, _) = await CreerAsync();

        vm.NouveauLibelle = "Travaux pratiques";
        Assert.Equal("TRAVAUX_PRATIQUES", vm.NouveauCode);

        vm.NouveauCode = "TP";
        vm.NouveauLibelle = "Travaux pratiques notés";
        Assert.Equal("TP", vm.NouveauCode);
    }

    [Fact]
    public async Task Un_type_est_cree_avec_un_code_en_majuscules_et_un_message_qui_le_nomme()
    {
        var (vm, types, _, _) = await CreerAsync();

        vm.NouveauLibelle = "  Travaux pratiques ";
        vm.NouveauCode = "tp";
        await vm.AjouterCommand.ExecuteAsync(null);

        var cree = types.Types.Single(t => !t.Systeme);
        Assert.Equal("TP", cree.Code);
        Assert.Equal("Travaux pratiques", cree.Libelle);
        Assert.Equal("Le type d'évaluation « Travaux pratiques » est ajouté. Il apparaît dans la saisie des notes.", vm.MessageSucces);
        Assert.Equal(string.Empty, vm.NouveauLibelle);
        Assert.Equal(string.Empty, vm.NouveauCode);
        Assert.Contains(vm.Types, t => t.Code == "TP");
    }

    [Fact]
    public async Task Un_code_reserve_a_un_type_systeme_est_refuse_avec_un_message_dedie()
    {
        var (vm, types, _, _) = await CreerAsync();

        vm.NouveauLibelle = "Mon examen";
        vm.NouveauCode = "examen";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Ce code est réservé à un type fourni par GénieSchool. Choisissez-en un autre.", vm.NouveauCodeErreur);
        Assert.Single(types.Types, t => t.Code == "EXAMEN");
        Assert.Equal(2, types.Types.Count);
    }

    [Theory]
    [InlineData("T P", "Le code ne peut contenir que des lettres, des chiffres, « - » et « _ » (sans espace ni accent).")]
    [InlineData("TÉ", "Le code ne peut contenir que des lettres, des chiffres, « - » et « _ » (sans espace ni accent).")]
    public async Task Un_code_avec_espace_ou_accent_est_refuse(string code, string message)
    {
        var (vm, _, _, _) = await CreerAsync();

        vm.NouveauLibelle = "Test";
        vm.NouveauCode = code;

        Assert.Equal(message, vm.NouveauCodeErreur);
    }

    [Fact]
    public async Task Un_libelle_deja_pris_est_refuse_meme_ecrit_differemment()
    {
        var (vm, _, _, _) = await CreerAsync();

        vm.NouveauLibelle = "DEVOIR";

        Assert.Equal("Un type équivalent existe déjà.", vm.NouveauLibelleErreur);
    }

    [Fact]
    public async Task Un_echec_technique_donne_le_message_de_l_option()
    {
        var (vm, _, _, _) = await CreerAsync(t => t.EchecEcriture = new InvalidOperationException("UNIQUE constraint failed"));

        vm.NouveauLibelle = "Oral";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Le type d'évaluation n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.", vm.MessageErreur);
        Assert.DoesNotContain("UNIQUE", vm.MessageErreur);
    }

    [Fact]
    public async Task Un_type_systeme_ne_se_modifie_ni_ne_s_archive()
    {
        var (vm, types, _, modal) = await CreerAsync();
        modal.ReponseConfirmation = true;

        await vm.ModifierCommand.ExecuteAsync(vm.Types[0]);
        await vm.ArchiverCommand.ExecuteAsync(vm.Types[0]);

        Assert.Equal(0, modal.NombreOuvertures);
        Assert.Empty(modal.Confirmations);
        Assert.Empty(types.Archives);
    }

    [Fact]
    public async Task Renommer_un_type_ouvre_la_modale_et_annonce_la_modification()
    {
        var perso = new TypeEvaluationApiDto(Guid.NewGuid(), "TP", "Travaux pratiques", false);
        var (vm, _, _, modal) = await CreerAsync(t => t.Types.Add(perso));
        modal.Resultat = true;

        await vm.ModifierCommand.ExecuteAsync(vm.Types.First(t => t.Code == "TP"));

        Assert.IsType<ModifierTypeEvaluationViewModel>(modal.DerniereModale);
        Assert.Equal("Le type d'évaluation « Travaux pratiques » est modifié.", vm.MessageSucces);
    }

    [Fact]
    public async Task Archiver_un_type_utilise_est_refuse_et_suggere_de_le_renommer()
    {
        var perso = new TypeEvaluationApiDto(Guid.NewGuid(), "TP", "Travaux pratiques", false);
        var (vm, types, dependants, modal) = await CreerAsync(t => t.Types.Add(perso));
        dependants.TypeEvaluation = new DependantsArchivage([new ElementDependant("évaluation", "évaluations", 12)]);

        await vm.ArchiverCommand.ExecuteAsync(vm.Types.First(t => t.Code == "TP"));

        Assert.Equal("Le type « Travaux pratiques » est utilisé par 12 évaluations : il ne peut pas être archivé. Vous pouvez en modifier le libellé.", vm.MessageErreur);
        Assert.Empty(modal.Confirmations);
        Assert.Empty(types.Archives);
    }

    [Fact]
    public async Task Archiver_un_type_libre_apres_confirmation_le_retire_de_la_liste()
    {
        var perso = new TypeEvaluationApiDto(Guid.NewGuid(), "TP", "Travaux pratiques", false);
        var (vm, types, _, modal) = await CreerAsync(t => t.Types.Add(perso));
        modal.ReponseConfirmation = true;

        await vm.ArchiverCommand.ExecuteAsync(vm.Types.First(t => t.Code == "TP"));

        Assert.Equal([perso.Id], types.Archives);
        Assert.Equal("Le type d'évaluation « Travaux pratiques » est archivé.", vm.MessageSucces);
        Assert.DoesNotContain(vm.Types, t => t.Code == "TP");
    }

    [Fact]
    public async Task Sans_permission_la_section_est_en_lecture_seule()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Enseignant", ["note.consulter"]);
        var (vm, types, _, _) = await CreerAsync();

        Assert.True(vm.EstEnLectureSeule);
        Assert.False(vm.PeutAjouter);

        vm.NouveauLibelle = "Oral";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal(2, types.Types.Count);
    }

    [Fact]
    public async Task Un_echec_de_chargement_verrouille_la_creation()
    {
        var (vm, _, _, _) = await CreerAsync(t => t.EchecLecture = new InvalidOperationException("boom"));

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Les types d'évaluation n'ont pas pu être chargés sur ce poste.", vm.ErreurChargement);
        Assert.False(vm.PeutAjouter);
    }
}
