using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Modales de Paramètres &gt; Académique &gt; Bulletins (RAPPORT.md §119) : le nom d'une copie et la modification d'un modèle
/// (titre, en-tête, rangs, colonnes, cases). Les règles sont celles du Domaine, le même message sous le champ qu'au service.</summary>
public class ModifierModeleBulletinViewModelTests
{
    private static readonly IReadOnlyList<string> AutresNoms = ["Bulletin 6e", "Bulletin BTS"];

    private static (ModifierModeleBulletinViewModel Vm, FauxModelesBulletin Gestion, GabaritBulletinApiDto Modele) Creer(
        DefinitionModeleBulletin? definition = null)
    {
        var modele = FauxGabarits.Propre("Collège Saint-Jean", definition ?? ModelesBulletinPrets.CollegeLycee);
        var gestion = new FauxModelesBulletin();
        return (new ModifierModeleBulletinViewModel(modele, gestion, AutresNoms), gestion, modele);
    }

    /// <summary>Les composantes en texte : la définition a fait un aller-retour en JSON, ses listes ne sont plus les mêmes objets.</summary>
    private static string[] Resume(ReglesCalculBulletin calcul) =>
        calcul.Composantes.Select(c => $"{c.Code}|{c.Libelle}|{c.Poids}|{string.Join(',', c.Categories)}").ToArray();

    [Fact]
    public void La_modale_part_des_valeurs_du_modele()
    {
        var (vm, _, modele) = Creer();
        var presentation = ModelesBulletinPrets.CollegeLycee.Presentation;

        Assert.Equal("Collège Saint-Jean", vm.Nom);
        Assert.Equal(presentation.Titre, vm.TitreBulletin);
        Assert.Equal(presentation.LignesEntete, vm.EnteteTexte.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal(ModelesBulletinPrets.CollegeLycee.Calcul.RangGeneral, vm.RangGeneral);
        Assert.True(vm.EstCollege);
        Assert.False(vm.EstProfessionnel);
        Assert.NotNull(modele.DefinitionTypee);
    }

    [Fact]
    public void Le_modele_professionnel_n_a_ni_visa_ni_rang_par_matiere()
    {
        var (vm, _, _) = Creer(ModelesBulletinPrets.FormationProfessionnelle);

        Assert.True(vm.EstProfessionnel);
        Assert.False(vm.EstCollege);
    }

    [Fact]
    public async Task Enregistrer_envoie_la_definition_modifiee_sans_toucher_aux_composantes_puis_ferme()
    {
        var (vm, gestion, modele) = Creer();
        bool? ferme = null;
        vm.Rattacher(r => ferme = r);
        vm.Nom = "Collège Saint-Jean 2026";
        vm.TitreBulletin = "  Bulletin de notes  ";
        vm.EnteteTexte = "École Saint-Jean\n\n   Niamey, Niger  \n";
        vm.ChoixConduiteTexte = "Bon\nPassable";
        vm.RangParMatiere = !ModelesBulletinPrets.CollegeLycee.Calcul.RangParMatiere;
        vm.ColonneVisa = false;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.True(ferme);
        var (id, nom, definition) = Assert.Single(gestion.Modifications);
        Assert.Equal(modele.Id, id);
        Assert.Equal("Collège Saint-Jean 2026", nom);
        Assert.Equal("Bulletin de notes", definition.Presentation.Titre);
        Assert.Equal(["École Saint-Jean", "Niamey, Niger"], definition.Presentation.LignesEntete);
        Assert.Equal(["Bon", "Passable"], definition.Presentation.ChoixConduite);
        Assert.False(definition.Presentation.ColonneVisa);
        Assert.Equal(!ModelesBulletinPrets.CollegeLycee.Calcul.RangParMatiere, definition.Calcul.RangParMatiere);
        Assert.Equal(Resume(ModelesBulletinPrets.CollegeLycee.Calcul), Resume(definition.Calcul));
        Assert.Equal(ModelesBulletinPrets.CollegeLycee.Presentation.Disposition, definition.Presentation.Disposition);
    }

    [Fact]
    public async Task Un_nom_vide_ou_deja_pris_est_refuse_sous_le_champ()
    {
        var (vm, gestion, _) = Creer();

        vm.Nom = "   ";
        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.Equal("Le nom du modèle est obligatoire.", vm.NomErreur);

        vm.Nom = "bulletin 6E";
        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.Equal("Un autre modèle de l'école porte déjà ce nom.", vm.NomErreur);

        Assert.Empty(gestion.Modifications);
    }

    [Fact]
    public async Task Un_titre_vide_ou_trop_de_lignes_d_en_tete_sont_refuses()
    {
        var (vm, gestion, _) = Creer();

        vm.TitreBulletin = "";
        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.StartsWith("Le titre du bulletin est obligatoire", vm.TitreErreur);

        vm.TitreBulletin = "Bulletin";
        vm.EnteteTexte = string.Join('\n', Enumerable.Range(1, 7).Select(i => $"Ligne {i}"));
        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.Equal("L'en-tête compte au plus 6 lignes.", vm.TitreErreur);

        Assert.Empty(gestion.Modifications);
    }

    [Fact]
    public async Task Corriger_le_champ_efface_son_message()
    {
        var (vm, _, _) = Creer();
        vm.Nom = "";
        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.NotNull(vm.NomErreur);

        vm.Nom = "Nouveau nom";

        Assert.Null(vm.NomErreur);
    }

    [Fact]
    public async Task Un_refus_du_service_reste_affiche_dans_la_modale_sans_la_fermer()
    {
        var (vm, gestion, _) = Creer();
        bool? ferme = null;
        vm.Rattacher(r => ferme = r);
        gestion.Echec = new DomainException("Un modèle fourni par GénieSchool ne se modifie pas : dupliquez-le, puis modifiez la copie.");

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(ferme);
        Assert.Equal("Un modèle fourni par GénieSchool ne se modifie pas : dupliquez-le, puis modifiez la copie.", vm.MessageErreur);
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public async Task Une_panne_inattendue_donne_un_message_clair()
    {
        var (vm, gestion, _) = Creer();
        gestion.Echec = new InvalidOperationException("disque plein");

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Le modèle n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.", vm.MessageErreur);
    }

    [Fact]
    public void Annuler_ferme_sans_enregistrer()
    {
        var (vm, gestion, _) = Creer();
        bool? ferme = null;
        vm.Rattacher(r => ferme = r);

        vm.AnnulerCommand.Execute(null);

        Assert.False(ferme);
        Assert.Empty(gestion.Modifications);
    }

    [Fact]
    public void Un_modele_a_la_definition_illisible_ne_s_ouvre_pas()
    {
        var modele = FauxGabarits.Propre("Ancien", ModelesBulletinPrets.CollegeLycee) with { Definition = "pas du json" };

        var erreur = Assert.Throws<DomainException>(() => new ModifierModeleBulletinViewModel(modele, new FauxModelesBulletin(), AutresNoms));

        Assert.Equal("Ce modèle n'a pas de définition lisible : il ne peut pas être modifié.", erreur.Message);
    }

    // ---------- Nom d'une copie ----------

    [Fact]
    public void Le_nom_d_une_copie_est_rogne_puis_renvoye()
    {
        var vm = new NomModeleBulletinViewModel("Dupliquer le modèle", "Copie de X", "Dupliquer", AutresNoms);
        var ferme = false;
        string? nom = null;
        vm.Rattacher(r => { ferme = true; nom = r; });
        vm.Nom = "  Bulletin 5e  ";

        vm.ConfirmerCommand.Execute(null);

        Assert.True(ferme);
        Assert.Equal("Bulletin 5e", nom);
    }

    [Fact]
    public void Le_nom_d_une_copie_ne_peut_etre_ni_vide_ni_deja_pris_ni_trop_long()
    {
        var vm = new NomModeleBulletinViewModel("Dupliquer le modèle", "Copie de X", "Dupliquer", AutresNoms);
        var ferme = false;
        vm.Rattacher(_ => ferme = true);

        vm.Nom = "";
        vm.ConfirmerCommand.Execute(null);
        Assert.Equal("Le nom du modèle est obligatoire.", vm.NomErreur);

        vm.Nom = "Bulletin 6e";
        vm.ConfirmerCommand.Execute(null);
        Assert.Equal("Un autre modèle de l'école porte déjà ce nom.", vm.NomErreur);

        vm.Nom = new string('x', 81);
        vm.ConfirmerCommand.Execute(null);
        Assert.Equal("Le nom du modèle ne peut pas dépasser 80 caractères.", vm.NomErreur);

        Assert.False(ferme);
    }

    [Fact]
    public void Annuler_le_nom_d_une_copie_renvoie_null()
    {
        var vm = new NomModeleBulletinViewModel("Dupliquer le modèle", "Copie de X", "Dupliquer", AutresNoms);
        var ferme = false;
        string? nom = "inchangé";
        vm.Rattacher(r => { ferme = true; nom = r; });

        vm.AnnulerCommand.Execute(null);

        Assert.True(ferme);
        Assert.Null(nom);
    }
}
