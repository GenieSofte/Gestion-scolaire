using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Section « Bulletins » de Paramètres &gt; Académique (RAPPORT.md §119) : une ligne par modèle (sa dernière version), les
/// modèles fournis verrouillés, la copie, la modification, le modèle par défaut, le retrait et le modèle de chaque niveau.</summary>
[Collection("État applicatif statique séquentiel")]
public class ModelesBulletinViewModelTests : IDisposable
{
    public ModelesBulletinViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private sealed record Contexte(
        ModelesBulletinViewModel Vm, FauxGabarits Gabarits, FauxNiveaux Niveaux, FauxModelesBulletin Gestion, FauxServiceModal Modal,
        GabaritBulletinApiDto College, GabaritBulletinApiDto Pro, GabaritBulletinApiDto Perso);

    private static async Task<Contexte> CreerAsync(Action<FauxGabarits, FauxNiveaux>? preparer = null)
    {
        var gabarits = new FauxGabarits();
        var college = FauxGabarits.Fourni(ModelesBulletinPrets.NomCollegeLycee, ModelesBulletinPrets.CollegeLycee);
        var pro = FauxGabarits.Fourni(ModelesBulletinPrets.NomFormationProfessionnelle, ModelesBulletinPrets.FormationProfessionnelle);
        var perso = FauxGabarits.Propre("Collège Saint-Jean", ModelesBulletinPrets.CollegeLycee, parDefaut: true);
        gabarits.Gabarits.AddRange([perso, pro, college]);
        var niveaux = new FauxNiveaux();
        preparer?.Invoke(gabarits, niveaux);

        var gestion = new FauxModelesBulletin();
        var modal = new FauxServiceModal();
        var vm = new ModelesBulletinViewModel(gabarits, niveaux, gestion, modal);
        await vm.ChargerAsync();
        return new Contexte(vm, gabarits, niveaux, gestion, modal, college, pro, perso);
    }

    [Fact]
    public async Task Les_modeles_fournis_passent_en_premier_et_le_modele_par_defaut_de_l_ecole_est_marque()
    {
        var c = await CreerAsync();

        Assert.Equal([ModelesBulletinPrets.NomCollegeLycee, ModelesBulletinPrets.NomFormationProfessionnelle, "Collège Saint-Jean"],
            c.Vm.Modeles.Select(m => m.Nom));
        Assert.True(c.Vm.Modeles[0].EstSysteme);
        Assert.Equal("Fourni par GénieSchool", c.Vm.Modeles[0].OrigineTexte);
        Assert.Equal("Propre à votre établissement", c.Vm.Modeles[2].OrigineTexte);
        Assert.True(c.Vm.Modeles[2].EstPersonnalise);
        Assert.True(c.Vm.Modeles[2].EstParDefaut);
        Assert.False(c.Vm.Modeles[0].EstParDefaut);
        Assert.Equal("Mise en page « Collège / lycée »", c.Vm.Modeles[0].DispositionTexte);
        Assert.Equal("Mise en page « Formation professionnelle »", c.Vm.Modeles[1].DispositionTexte);
    }

    [Fact]
    public async Task Sans_modele_de_l_ecole_par_defaut_le_modele_fourni_par_defaut_est_marque()
    {
        var c = await CreerAsync((gabarits, _) =>
        {
            gabarits.Gabarits.Clear();
            gabarits.Gabarits.Add(FauxGabarits.Fourni(ModelesBulletinPrets.NomCollegeLycee, ModelesBulletinPrets.CollegeLycee) with { ParDefaut = true });
        });

        Assert.Single(c.Vm.Modeles);
        Assert.True(c.Vm.Modeles[0].EstParDefaut);
    }

    [Fact]
    public async Task Un_modele_modifie_n_apparait_qu_une_fois_sous_sa_derniere_version()
    {
        var premiere = FauxGabarits.Propre("Mon modèle", ModelesBulletinPrets.CollegeLycee, version: 1, archive: true);
        var c = await CreerAsync((gabarits, _) =>
        {
            gabarits.Gabarits.Add(premiere);
            gabarits.Gabarits.Add(FauxGabarits.Propre("Mon modèle", ModelesBulletinPrets.CollegeLycee, version: 2, famille: premiere.Id));
        });

        var lignes = c.Vm.Modeles.Where(m => m.Nom == "Mon modèle").ToList();

        Assert.Single(lignes);
        Assert.Equal("Version 2", lignes[0].VersionTexte);
    }

    [Fact]
    public async Task Chaque_niveau_propose_les_modeles_et_affiche_celui_qu_il_utilise()
    {
        var niveau6 = new NiveauClasseApiDto(Guid.NewGuid(), "6e", CycleApi.College);
        var niveauPro = new NiveauClasseApiDto(Guid.NewGuid(), "BTS 1", CycleApi.Lycee);
        var c = await CreerAsync((_, niveaux) => niveaux.Niveaux.AddRange([niveau6, niveauPro]));
        c.Niveaux.Niveaux[1] = niveauPro with { ModeleBulletinId = c.Pro.Famille };
        await c.Vm.ChargerAsync();

        Assert.Equal(["6e", "BTS 1"], c.Vm.Niveaux.Select(n => n.Nom));
        Assert.Equal(4, c.Vm.Niveaux[0].Choix.Count);
        Assert.Null(c.Vm.Niveaux[0].Choix[0].Famille);
        Assert.Equal("Modèle par défaut de l'école", c.Vm.Niveaux[0].Selection.Libelle);
        Assert.Equal(c.Pro.Famille, c.Vm.Niveaux[1].Selection.Famille);
        Assert.Empty(c.Gestion.Affectations);
    }

    [Fact]
    public async Task Choisir_un_modele_pour_un_niveau_l_enregistre_puis_le_retour_au_defaut_aussi()
    {
        var niveau = new NiveauClasseApiDto(Guid.NewGuid(), "6e", CycleApi.College);
        var c = await CreerAsync((_, niveaux) => niveaux.Niveaux.Add(niveau));
        var ligne = c.Vm.Niveaux[0];

        ligne.Selection = ligne.Choix.First(x => x.Famille == c.Pro.Famille);
        Assert.Equal([(niveau.Id, (Guid?)c.Pro.Famille)], c.Gestion.Affectations);
        Assert.Equal($"Le niveau « 6e » utilise désormais le modèle « {ModelesBulletinPrets.NomFormationProfessionnelle} ».", c.Vm.MessageSucces);

        ligne.Selection = ligne.Choix[0];
        Assert.Equal((niveau.Id, (Guid?)null), c.Gestion.Affectations[1]);
        Assert.Equal("Le niveau « 6e » utilise désormais le modèle par défaut de l'école.", c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Un_echec_d_affectation_affiche_un_message_clair()
    {
        var niveau = new NiveauClasseApiDto(Guid.NewGuid(), "6e", CycleApi.College);
        var c = await CreerAsync((_, niveaux) => niveaux.Niveaux.Add(niveau));
        c.Gestion.Echec = new DomainException("Ce modèle n'est plus proposé : choisissez-en un autre.");

        c.Vm.Niveaux[0].Selection = c.Vm.Niveaux[0].Choix[1];
        await Task.Yield();

        Assert.Equal("Ce modèle n'est plus proposé : choisissez-en un autre.", c.Vm.MessageErreur);
    }

    [Fact]
    public async Task Dupliquer_demande_le_nom_de_la_copie_puis_la_cree()
    {
        var c = await CreerAsync();
        c.Modal.Resultat = "Bulletin 6e";

        await c.Vm.DupliquerCommand.ExecuteAsync(c.Vm.Modeles[0]);

        var modale = Assert.IsType<NomModeleBulletinViewModel>(c.Modal.DerniereModale);
        Assert.Equal("Dupliquer le modèle", modale.Titre);
        Assert.Equal($"Copie de {ModelesBulletinPrets.NomCollegeLycee}", modale.Nom);
        Assert.Equal([(c.College.Id, "Bulletin 6e")], c.Gestion.Duplications);
        Assert.Contains("« Bulletin 6e »", c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Dupliquer_annule_ne_cree_rien()
    {
        var c = await CreerAsync();
        c.Modal.Resultat = null;

        await c.Vm.DupliquerCommand.ExecuteAsync(c.Vm.Modeles[0]);

        Assert.Empty(c.Gestion.Duplications);
        Assert.Null(c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Un_echec_de_copie_affiche_un_message_sans_planter()
    {
        var c = await CreerAsync();
        c.Modal.Resultat = "Bulletin 6e";
        c.Gestion.Echec = new DomainException("Un autre modèle de l'école porte déjà ce nom.");

        await c.Vm.DupliquerCommand.ExecuteAsync(c.Vm.Modeles[0]);

        Assert.Equal("Un autre modèle de l'école porte déjà ce nom.", c.Vm.MessageErreur);
        Assert.Null(c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Un_modele_fourni_ne_se_modifie_pas()
    {
        var c = await CreerAsync();

        await c.Vm.ModifierCommand.ExecuteAsync(c.Vm.Modeles[0]);

        Assert.Equal(0, c.Modal.NombreOuvertures);
    }

    [Fact]
    public async Task Modifier_un_modele_de_l_ecole_ouvre_la_modale_puis_confirme()
    {
        var c = await CreerAsync();
        c.Modal.Resultat = true;

        await c.Vm.ModifierCommand.ExecuteAsync(c.Vm.Modeles[2]);

        Assert.IsType<ModifierModeleBulletinViewModel>(c.Modal.DerniereModale);
        Assert.Equal("Le modèle « Collège Saint-Jean » est modifié.", c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Modifier_annule_ne_dit_rien()
    {
        var c = await CreerAsync();
        c.Modal.Resultat = false;

        await c.Vm.ModifierCommand.ExecuteAsync(c.Vm.Modeles[2]);

        Assert.Equal(1, c.Modal.NombreOuvertures);
        Assert.Null(c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Choisir_le_modele_par_defaut_de_l_ecole()
    {
        var c = await CreerAsync();
        var autre = FauxGabarits.Propre("Lycée technique", ModelesBulletinPrets.FormationProfessionnelle);
        c.Gabarits.Gabarits.Add(autre);
        await c.Vm.ChargerAsync();
        var ligne = c.Vm.Modeles.First(m => m.Id == autre.Id);

        await c.Vm.DefinirParDefautCommand.ExecuteAsync(ligne);

        Assert.Equal([autre.Id], c.Gestion.ParDefaut);
        Assert.Equal("« Lycée technique » est le modèle par défaut de l'école.", c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Le_modele_deja_par_defaut_ou_fourni_n_est_pas_redefini()
    {
        var c = await CreerAsync();

        await c.Vm.DefinirParDefautCommand.ExecuteAsync(c.Vm.Modeles[2]);
        await c.Vm.DefinirParDefautCommand.ExecuteAsync(c.Vm.Modeles[0]);

        Assert.Empty(c.Gestion.ParDefaut);
    }

    [Fact]
    public async Task Retirer_un_modele_demande_confirmation_puis_l_archive()
    {
        var c = await CreerAsync();
        c.Modal.ReponseConfirmation = true;

        await c.Vm.ArchiverCommand.ExecuteAsync(c.Vm.Modeles[2]);

        Assert.Equal([c.Perso.Id], c.Gestion.Archives);
        Assert.True(c.Modal.Confirmations.Single().Destructif);
        Assert.Equal("Le modèle « Collège Saint-Jean » est retiré.", c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Retirer_refuse_par_le_service_laisse_la_modale_ouverte_avec_le_motif()
    {
        var c = await CreerAsync();
        c.Modal.ReponseConfirmation = true;
        c.Gestion.Echec = new DomainException("Le modèle « Collège Saint-Jean » est utilisé par le niveau 6e. Affectez-leur un autre modèle avant de le retirer.");

        await c.Vm.ArchiverCommand.ExecuteAsync(c.Vm.Modeles[2]);

        Assert.Null(c.Vm.MessageSucces);
        Assert.Contains("est utilisé par le niveau 6e", c.Modal.DerniereErreurAction?.Message);
    }

    [Fact]
    public async Task Un_modele_fourni_ne_se_retire_pas()
    {
        var c = await CreerAsync();
        c.Modal.ReponseConfirmation = true;

        await c.Vm.ArchiverCommand.ExecuteAsync(c.Vm.Modeles[0]);

        Assert.Empty(c.Modal.Confirmations);
        Assert.Empty(c.Gestion.Archives);
    }

    [Fact]
    public async Task Sans_permission_la_section_est_en_lecture_seule()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Enseignant", ["note.consulter"]);
        var c = await CreerAsync();
        c.Modal.Resultat = "Copie";

        Assert.True(c.Vm.EstEnLectureSeule);
        Assert.False(c.Vm.ActionsPossibles);

        await c.Vm.DupliquerCommand.ExecuteAsync(c.Vm.Modeles[0]);

        Assert.Equal(0, c.Modal.NombreOuvertures);
        Assert.Empty(c.Gestion.Duplications);
        Assert.Equal(GardeDroits.MessageRefus("dupliquer un modèle de bulletin"), c.Vm.MessageErreur);
    }

    [Fact]
    public async Task Un_echec_de_chargement_verrouille_les_actions()
    {
        var c = await CreerAsync((gabarits, _) => gabarits.EchecLecture = new InvalidOperationException("boom"));

        Assert.True(c.Vm.ChargementEchoue);
        Assert.Equal("Les modèles de bulletin n'ont pas pu être chargés sur ce poste.", c.Vm.ErreurChargement);
        Assert.False(c.Vm.ActionsPossibles);
    }

    [Fact]
    public async Task Un_modele_a_la_definition_illisible_reste_liste_mais_ne_se_duplique_pas()
    {
        var c = await CreerAsync((gabarits, _) =>
            gabarits.Gabarits.Add(FauxGabarits.Propre("Ancien modèle", ModelesBulletinPrets.CollegeLycee) with { Definition = "{pas du json" }));
        var ligne = c.Vm.Modeles.Single(m => m.Nom == "Ancien modèle");
        c.Modal.Resultat = "Copie";

        await c.Vm.DupliquerCommand.ExecuteAsync(ligne);

        Assert.False(ligne.EstUtilisable);
        Assert.Equal("Définition illisible sur ce poste", ligne.ResumeCalcul);
        Assert.Empty(c.Gestion.Duplications);
        Assert.Equal(0, c.Modal.NombreOuvertures);
    }
}
