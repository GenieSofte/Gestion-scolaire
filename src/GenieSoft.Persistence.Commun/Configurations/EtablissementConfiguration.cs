using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class EtablissementConfiguration : IEntityTypeConfiguration<Etablissement>
{
    /// <summary>Trois couleurs « #RRGGBB » et leurs deux séparateurs : 23 caractères.</summary>
    public const int LongueurCouleurs = 30;

    /// <summary>60 régions de 100 caractères au plus, une par ligne.</summary>
    public const int LongueurRegions = Pays.NombreRegionsMax * (Pays.LongueurRegion + 1);

    public void Configure(EntityTypeBuilder<Etablissement> builder)
    {
        builder.ToTable("etablissement");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("etablissement_id");
        builder.Property(e => e.PaysId).HasColumnName("pays_id").IsRequired();
        builder.Property(e => e.Nom).HasColumnName("nom").IsRequired().HasMaxLength(200);
        builder.Property(e => e.Secteur).HasColumnName("secteur").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.Ville).HasColumnName("ville").HasMaxLength(100);
        builder.Property(e => e.Region).HasColumnName("region").HasMaxLength(100);
        builder.Property(e => e.Actif).HasColumnName("actif").IsRequired();
        builder.Property(e => e.LogoUrl).HasColumnName("logo_url");
        builder.Property(e => e.Telephone).HasColumnName("telephone").HasMaxLength(30);
        builder.Property(e => e.Email).HasColumnName("email").HasMaxLength(200);
        builder.Property(e => e.NomSignataire).HasColumnName("nom_signataire").HasMaxLength(200);
        builder.Property(e => e.FonctionSignataire).HasColumnName("fonction_signataire").HasMaxLength(200);
        builder.Property(e => e.NumeroAgrement).HasColumnName("numero_agrement").HasMaxLength(100);
        builder.Property(e => e.SeuilMoyennePassage).HasColumnName("seuil_moyenne_passage").HasColumnType("decimal(4,2)").IsRequired();
        builder.Property(e => e.NoteConduiteParDefaut).HasColumnName("note_conduite_par_defaut").HasColumnType("decimal(4,2)");
        builder.Property(e => e.CoefficientConduite).HasColumnName("coefficient_conduite").HasColumnType("decimal(4,2)");
        builder.Property(e => e.EmploiDuTempsHebdomadaire).HasColumnName("emploi_du_temps_hebdomadaire");
        builder.Property(e => e.DelaiJustificationAbsenceJours).HasColumnName("delai_justification_absence_jours").IsRequired();
        builder.Property(e => e.CapaciteMaxClasse).HasColumnName("capacite_max_classe").IsRequired();
        builder.Property(e => e.BlocageBulletinSiImpaye).HasColumnName("blocage_bulletin_si_impaye").IsRequired();
        builder.Property(e => e.GenerationMatriculeAutomatique).HasColumnName("generation_matricule_automatique").IsRequired();
        // Modèle du matricule automatique (RAPPORT.md §139).
        builder.Property(e => e.MatriculePrefixe).HasColumnName("matricule_prefixe").HasMaxLength(10);
        builder.Property(e => e.MatriculeAnnee).HasColumnName("matricule_annee").HasConversion<int>().IsRequired();
        builder.Property(e => e.MatriculeChiffres).HasColumnName("matricule_chiffres").IsRequired().HasDefaultValue(4);
        builder.Property(e => e.MatriculeNumeroDepart).HasColumnName("matricule_numero_depart").IsRequired().HasDefaultValue(1);
        builder.Property(e => e.MatriculeRemiseAnnuelle).HasColumnName("matricule_remise_annuelle").IsRequired();
        builder.Property(e => e.MatriculeAutomatiqueVerrouille).HasColumnName("matricule_automatique_verrouille").IsRequired();
        builder.Ignore(e => e.FormatMatricule);
        builder.Property(e => e.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(e => e.MaxAppareils).HasColumnName("max_appareils");
        builder.Property(e => e.EstSuspendu).HasColumnName("est_suspendu").IsRequired().HasDefaultValue(false);
        builder.Property(e => e.MotifSuspension).HasColumnName("motif_suspension").HasMaxLength(500);
        builder.Property(e => e.DateSuspension).HasColumnName("date_suspension");
        builder.Property(e => e.NomPays).HasColumnName("nom_pays").HasMaxLength(Pays.LongueurNom);
        builder.Property(e => e.CouleursDrapeau).HasColumnName("couleurs_drapeau").HasMaxLength(LongueurCouleurs);
        builder.Property(e => e.RegionsPays).HasColumnName("regions_pays").HasMaxLength(LongueurRegions);
        builder.Property(e => e.LibelleDirectionRegionalePays).HasColumnName("libelle_direction_regionale_pays")
            .HasMaxLength(Pays.LongueurLibelleDirectionRegionale);
        builder.Property(e => e.IntituleEtat).HasColumnName("intitule_etat").HasMaxLength(Pays.LongueurIntituleEtat);
        builder.Property(e => e.DeviseNationale).HasColumnName("devise_nationale").HasMaxLength(Pays.LongueurDeviseNationale);
        builder.Property(e => e.MinistereGeneral).HasColumnName("ministere_general").HasMaxLength(Pays.LongueurMinistere);
        builder.Property(e => e.MinistereProfessionnel).HasColumnName("ministere_professionnel").HasMaxLength(Pays.LongueurMinistere);
        builder.Property(e => e.DirectionRegionale).HasColumnName("direction_regionale").HasMaxLength(Etablissement.LongueurDirectionRegionale);
        // Teinte de la carte scolaire (RAPPORT.md §127.6-B, lot 2) : vert pour les établissements existants.
        builder.Property(e => e.CouleurCarte).HasColumnName("couleur_carte").HasMaxLength(CouleursCarteScolaire.LongueurMax)
            .HasDefaultValue(CouleursCarteScolaire.ParDefaut).IsRequired();
        // Signature et cachet numériques sur les cartes, ou zone vide à signer à la main (RAPPORT.md §127.5, lot 4) : zone vide par défaut.
        builder.Property(e => e.SignatureNumeriqueCarte).HasColumnName("signature_numerique_carte").HasDefaultValue(false).IsRequired();
        // Logo de la carte : en filigrane par défaut, ou dans l'en-tête (RAPPORT.md §208).
        builder.Property(e => e.LogoCarteEnTete).HasColumnName("logo_carte_en_tete").HasDefaultValue(false).IsRequired();
        builder.Property(e => e.CleVerificationCarte).HasColumnName("cle_verification_carte").HasMaxLength(64);
        // Code de l'école dans le lien des cartes (RAPPORT.md §231) : unique, la page publique retrouve l'école par lui.
        builder.Property(e => e.CodeEcoleCarte).HasColumnName("code_ecole_carte").HasMaxLength(CodeVerificationCarte.LongueurCodeEcole);
        builder.HasIndex(e => e.CodeEcoleCarte).IsUnique();
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Pays>().WithMany().HasForeignKey(e => e.PaysId).OnDelete(DeleteBehavior.Restrict);
    }
}
