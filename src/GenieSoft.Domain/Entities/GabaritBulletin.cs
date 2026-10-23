using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Modèle de bulletin (RAPPORT.md §114.6.1). Chaque ligne est UNE version : un bulletin garde la version qui l'a
/// produit (<see cref="Bulletin.GabaritBulletinId"/>), et les versions d'un même modèle partagent <see cref="FamilleId"/>.
/// La définition typée (<see cref="Definition"/>, JSON) remplace <see cref="EnteteHtml"/>, <see cref="PiedPageHtml"/> et
/// <see cref="ConfigurationMisePage"/>, qui ne sont plus lus.</summary>
public sealed class GabaritBulletin : EntiteBase, IEntiteHybrideEtablissement
{
    public string Nom { get; private set; } = null!;
    public string? EnteteHtml { get; private set; }
    public string? PiedPageHtml { get; private set; }
    public string? ConfigurationMisePage { get; private set; }
    public bool ParDefaut { get; private set; }
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }
    public bool ValidationAvantPublication { get; private set; }

    /// <summary>Définition typée, JSON versionné (<see cref="DefinitionModeleBulletin"/>). Null sur une ligne d'avant le
    /// lot 2 jamais réenregistrée.</summary>
    public string? Definition { get; private set; }

    /// <summary>Numéro de version dans la famille (1, 2…).</summary>
    public int Version { get; private set; } = 1;

    /// <summary>Identifiant commun à toutes les versions d'un modèle ; null sur une ligne d'avant le lot 2 (sa famille est
    /// alors son propre identifiant, voir <see cref="Famille"/>).</summary>
    public Guid? FamilleId { get; private set; }

    /// <summary>Version remplacée par une plus récente, ou modèle retiré : plus proposé, toujours lisible.</summary>
    public bool Archive { get; private set; }

    public Guid Famille => FamilleId ?? Id;

    /// <summary>La définition lue, ou null si elle est absente ou illisible.</summary>
    public DefinitionModeleBulletin? DefinitionTypee => DefinitionModeleBulletin.Lire(Definition);

    private GabaritBulletin()
    {
    }

    public GabaritBulletin(
        string nom, string? enteteHtml, string? piedPageHtml, string? configurationMisePage,
        bool parDefaut, bool systeme, Guid? etablissementId, bool validationAvantPublication)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du gabarit est obligatoire.");
        Garde.Longueur(nom, 150, "Le nom du gabarit");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un gabarit système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un gabarit personnalisé doit appartenir à un établissement.");

        Id = Guid.NewGuid();
        Nom = nom;
        EnteteHtml = enteteHtml;
        PiedPageHtml = piedPageHtml;
        ConfigurationMisePage = configurationMisePage;
        ParDefaut = parDefaut;
        Systeme = systeme;
        EtablissementId = etablissementId;
        ValidationAvantPublication = validationAvantPublication;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Nouveau modèle propre à un établissement (création ou duplication), version 1.</summary>
    public static GabaritBulletin CreerModele(string nom, DefinitionModeleBulletin definition, Guid etablissementId)
    {
        var modele = new GabaritBulletin(nom, null, null, null, false, false, etablissementId, true)
        {
            Definition = definition.Serialiser(),
        };
        modele.FamilleId = modele.Id;
        return modele;
    }

    /// <summary>Modifie cette version sur place : seulement si aucun bulletin validé ne l'utilise (sinon,
    /// <see cref="NouvelleVersion"/>). Les modèles fournis par GénieSchool ne se modifient pas : on les duplique.</summary>
    public void Modifier(string nom, DefinitionModeleBulletin definition, DateTime maintenant)
    {
        GarderModifiable();
        ValiderNom(nom);

        Nom = nom.Trim();
        Definition = definition.Serialiser();
        MarquerModifie(maintenant);
    }

    /// <summary>Version suivante du même modèle, quand celle-ci est déjà utilisée par des bulletins validés : la version
    /// actuelle est archivée (les anciens bulletins la gardent), la nouvelle prend sa place. Le statut « par défaut » se
    /// transfère dans un second temps (<see cref="RetirerParDefaut"/> puis <see cref="DefinirParDefaut"/>), pour ne jamais
    /// avoir deux modèles par défaut en même temps.</summary>
    public GabaritBulletin NouvelleVersion(string nom, DefinitionModeleBulletin definition, DateTime maintenant)
    {
        GarderModifiable();
        ValiderNom(nom);

        var suivante = new GabaritBulletin(nom.Trim(), null, null, null, false, false, EtablissementId, ValidationAvantPublication)
        {
            Definition = definition.Serialiser(),
            Version = Version + 1,
            FamilleId = Famille,
        };
        Archive = true;
        MarquerModifie(maintenant);
        return suivante;
    }

    /// <summary>Retire le modèle des choix proposés. Il reste lisible pour les bulletins qui l'ont utilisé.</summary>
    public void Archiver(DateTime maintenant)
    {
        if (Systeme)
            throw new DomainException("Un modèle fourni par GénieSchool ne peut pas être archivé.");

        Archive = true;
        ParDefaut = false;
        MarquerModifie(maintenant);
    }

    public void RetirerParDefaut(DateTime maintenant)
    {
        ParDefaut = false;
        MarquerModifie(maintenant);
    }

    public void DefinirParDefaut(DateTime maintenant)
    {
        if (Systeme)
            throw new DomainException("Un modèle fourni par GénieSchool ne peut pas devenir le modèle par défaut d'un établissement : dupliquez-le.");
        if (Archive)
            throw new DomainException("Un modèle archivé ne peut pas devenir le modèle par défaut.");

        ParDefaut = true;
        MarquerModifie(maintenant);
    }

    private void GarderModifiable()
    {
        if (Systeme)
            throw new DomainException("Un modèle fourni par GénieSchool ne se modifie pas : dupliquez-le, puis modifiez la copie.");
        if (Archive)
            throw new DomainException("Une version archivée d'un modèle ne se modifie plus.");
    }

    private static void ValiderNom(string nom)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du modèle est obligatoire.");
        Garde.Longueur(nom.Trim(), ReglesModeleBulletin.LongueurNomMax, "Le nom du modèle");
    }
}
