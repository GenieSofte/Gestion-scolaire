using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Résultat du traitement d'une ligne du fichier importé — affiché
/// tel quel dans la modale (voir <see cref="ImporterElevesViewModel.Resultats"/>).</summary>
public sealed record ResultatLigneImportEleve(int NumeroLigne, string NomAffiche, bool Succes, string Message);

/// <summary>
/// Modale "Importer des élèves" (2026-10-02, RAPPORT.md §39.17 — équipe
/// pluridisciplinaire). Remplace le bouton "Importer" du menu "…" d'
/// ElevesListeView, jusqu'ici purement décoratif : aucun endpoint de lot
/// n'existe côté Api, mais POST /api/eleves (<see cref="IEleveRepository.CreerEleveAsync"/>)
/// est déjà appelable ligne par ligne depuis le client — pas besoin d'en
/// créer un, juste de l'orchestrer réellement ici.
///
/// Rigueur délibérée :
/// - Chaque ligne est validée avec EXACTEMENT les mêmes bornes que "Nouvel
///   Élève" (<see cref="GenieSoft.Client.ViewModels.Eleves.ElevesNouveauViewModel"/>)
///   avant même d'être envoyée — une ligne manifestement invalide échoue
///   sans aller-retour réseau, et la vraie règle du Domaine tranche de
///   toute façon ensuite (matricule déjà utilisé, etc.) via les mêmes catch
///   qu'Inscrire().
/// - Rapport personnalisé ligne par ligne : jamais un message générique
///   "import échoué", toujours "ligne N (Prénom Nom) : raison".
/// - Durci (fichier plafonné à 2 Mo / 2000 lignes) pour ne pas noyer la
///   base locale ni la synchronisation en arrière-plan avec un fichier
///   disproportionné ; chaque champ reborné avant envoi, jamais une
///   confiance aveugle dans le CSV fourni.
/// - Tolérant sur la forme du fichier reçu (2026-10-19, constat réel :
///   "énormément d'erreurs partout" sur des fichiers Excel exportés en
///   ANSI, avec virgule, ou sans en-tête) — voir <see cref="DecoderContenu"/>
///   (BOM UTF-8/UTF-16 ou repli Windows-1252), <see cref="DetecterSeparateur"/>
///   (';'/','/tabulation) et <see cref="PremiereLigneEstEnTete"/> (en-tête
///   ignorée seulement si elle en est vraiment une).
/// - Matricule reste obligatoire par ligne (jamais auto-généré nulle part
///   dans ce projet, voir Eleve.cs) ; le statut n'est volontairement PAS
///   une colonne du fichier (les codes de statut varient par
///   établissement, un champ libre serait une source d'erreur bien plus
///   probable qu'utile) — tout élève importé est créé avec le statut de
///   code "ACTIF" de l'établissement, même règle que "Réactiver".
/// - Colonne "Classe" optionnelle (2026-10-05, constat réel : un
///   établissement entier sans AUCUNE ligne dans Inscription, parce que cet
///   import ne proposait aucun moyen d'affecter une classe — contrairement
///   à "Nouvel Élève", seul autre point d'entrée). Non trouvée/ambiguë/en
///   échec : un avertissement SUR LA LIGNE, jamais un échec de ligne — la
///   création de l'élève a réussi, l'affectation reste rattrapable depuis
///   "Nouvelle inscription".
/// </summary>
public partial class ImporterElevesViewModel : ModalViewModelBase<bool>
{
    /// <summary>Volontairement généreux mais borné : un établissement réel
    /// ne dépasse pas quelques milliers d'élèves, et un fichier bien plus
    /// gros ferait courir un import massif non supervisé (pas de aperçu
    /// ligne par ligne avant envoi dans cette première version).</summary>
    private const int TailleMaxOctets = 2 * 1024 * 1024;
    private const int NombreMaxLignes = 2000;

    private readonly IEleveRepository _serviceEleves;
    private readonly IStatutEleveRepository _serviceStatutsEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IAnneeScolaireRepository _serviceAnnees;

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial bool EstTermine { get; set; }

    [ObservableProperty]
    public partial string? MessageErreurFichier { get; set; }

    public ObservableCollection<ResultatLigneImportEleve> Resultats { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TexteResume))]
    [NotifyPropertyChangedFor(nameof(TousReussis))]
    public partial int NombreReussis { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TexteResume))]
    [NotifyPropertyChangedFor(nameof(TousReussis))]
    public partial int NombreEchecs { get; set; }

    public string TexteResume => NombreEchecs == 0
        ? $"{NombreReussis} élève(s) importé(s) avec succès."
        : $"{NombreReussis} élève(s) importé(s) avec succès. {NombreEchecs} échec(s) — voir le détail ci-dessous.";

    /// <summary>Pilote Classes.success/warn du Banner de résumé (voir
    /// ImporterElevesView.axaml) — vrai même si 0 ligne n'a réussi tant
    /// qu'aucune n'a non plus échoué (fichier vide déjà rejeté avant ce
    /// stade par MessageErreurFichier).</summary>
    public bool TousReussis => NombreEchecs == 0;

    public ImporterElevesViewModel(
        IEleveRepository serviceEleves, IStatutEleveRepository serviceStatutsEleves,
        IClasseRepository serviceClasses, IInscriptionRepository serviceInscriptions, IAnneeScolaireRepository serviceAnnees)
    {
        _serviceEleves = serviceEleves;
        _serviceStatutsEleves = serviceStatutsEleves;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _serviceAnnees = serviceAnnees;
    }

    /// <summary>Appelé par le code-behind pour le lien "Télécharger le
    /// modèle" — même séparation que <see cref="GenieSoft.Client.ViewModels.Eleves.ElevesListeViewModel.ConstruireExportCsv"/>
    /// (le sélecteur de fichiers Avalonia n'a rien à faire ici). Colonnes
    /// dans l'ordre fixe attendu par <see cref="ImporterAsync"/> — pas de
    /// mapping de colonnes dans cette première version : hors de portée
    /// pour un gain réel ici (un établissement important rarement plus
    /// qu'un fichier déjà dans ce format, et une UI de mapping est un
    /// chantier à part entière).</summary>
    public (string NomFichier, byte[] Contenu) ConstruireModeleCsv()
    {
        var builder = new StringBuilder();
        builder.AppendLine("Prenom;Nom;Matricule;DateNaissance;Sexe;LieuNaissance;EtablissementPrecedent;Classe");
        builder.AppendLine("Fatima;Souley;NE-LSA-2026-0101;2012-03-15;Féminin;Niamey;École primaire de Zinder;6e A");
        return ("modele-import-eleves.csv", Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    /// <summary>Appelé par le code-behind après que l'utilisateur a choisi
    /// un fichier. En-tête ignorée seulement si la 1re ligne non vide en
    /// est vraiment une (voir <see cref="PremiereLigneEstEnTete"/>) — valider
    /// son libellé mot pour mot aurait surtout été une source d'échecs
    /// frustrants pour un gain nul.</summary>
    public async Task ImporterAsync(byte[] contenu)
    {
        MessageErreurFichier = null;
        Resultats.Clear();
        NombreReussis = 0;
        NombreEchecs = 0;
        EstTermine = false;

        if (contenu.Length == 0)
        {
            MessageErreurFichier = "Ce fichier est vide.";
            return;
        }

        if (contenu.Length > TailleMaxOctets)
        {
            MessageErreurFichier = "Ce fichier dépasse 2 Mo — scindez-le en plusieurs imports.";
            return;
        }

        var texte = DecoderContenu(contenu);
        var lignes = texte.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0).ToList();
        if (lignes.Count == 0)
        {
            MessageErreurFichier = "Ce fichier ne contient aucune ligne de données (seulement l'en-tête, ou rien).";
            return;
        }

        var separateur = DetecterSeparateur(lignes[0]);
        var aUneLigneDEntete = PremiereLigneEstEnTete(AnalyserLigneCsv(lignes[0], separateur));
        var lignesDonnees = aUneLigneDEntete ? lignes.Skip(1).ToList() : lignes;
        if (lignesDonnees.Count == 0)
        {
            MessageErreurFichier = "Ce fichier ne contient aucune ligne de données (seulement l'en-tête, ou rien).";
            return;
        }

        if (lignesDonnees.Count > NombreMaxLignes)
        {
            MessageErreurFichier = $"Ce fichier contient plus de {NombreMaxLignes} lignes — scindez-le en plusieurs imports.";
            return;
        }

        EstEnCours = true;
        try
        {
            Guid? statutActifId;
            try
            {
                var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(CancellationToken.None);
                // Même correction que ElevesListeViewModel.ReactiverAsync
                // (2026-10-02, bug réel) : "ACTIF" est un code préféré, pas
                // le seul valide — tout statut avec CompteCommeActif=true
                // fait l'affaire.
                statutActifId = (statuts.FirstOrDefault(s => s.Code == "ACTIF")
                    ?? statuts.FirstOrDefault(s => s.CompteCommeActif))?.Id;
            }
            catch (AppelApiEchoueException ex)
            {
                MessageErreurFichier = $"Impossible de charger les statuts d'élève : {ex.Message}";
                return;
            }

            if (statutActifId is null)
            {
                MessageErreurFichier = "Aucun statut actif n'est configuré pour cet établissement — impossible d'importer.";
                return;
            }

            // Chargées une seule fois pour tout le fichier (pas par ligne) :
            // nécessaires seulement si au moins une ligne renseigne la
            // colonne "Classe", mais le coût de les charger "pour rien" est
            // négligeable face à un aller-retour par ligne.
            var classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            var annees = await _serviceAnnees.ObtenirAnneesScolairesAsync(CancellationToken.None);
            var dateFinParAnnee = annees.ToDictionary(a => a.Id, a => a.DateFin);

            var decalageNumero = aUneLigneDEntete ? 2 : 1; // +1 pour l'en-tête (si présente), +1 pour une indexation à 1
            for (var i = 0; i < lignesDonnees.Count; i++)
            {
                var numeroLigne = i + decalageNumero;
                await TraiterLigneAsync(numeroLigne, AnalyserLigneCsv(lignesDonnees[i], separateur), statutActifId.Value, classes, dateFinParAnnee);
            }
        }
        finally
        {
            EstEnCours = false;
            EstTermine = true;
        }
    }

    private async Task TraiterLigneAsync(
        int numeroLigne, string[] champs, Guid statutActifId,
        IReadOnlyList<ClasseApiDto> classes, IReadOnlyDictionary<Guid, DateTime> dateFinParAnnee)
    {
        string Champ(int index) => index < champs.Length ? champs[index].Trim() : string.Empty;

        var prenom = Champ(0);
        var nom = Champ(1);
        var matricule = Champ(2);
        var dateTexte = Champ(3);
        var sexeTexte = Champ(4);
        var lieuNaissance = Champ(5);
        var etablissementPrecedent = Champ(6);
        var classeTexte = Champ(7);

        var nomAffiche = $"{prenom} {nom}".Trim();
        if (nomAffiche.Length == 0) nomAffiche = $"(ligne {numeroLigne})";

        // Mêmes bornes, dans le même ordre, que ElevesNouveauViewModel.Inscrire
        // (RAPPORT.md §39.13) : une seule et même règle, jamais une version
        // divergente propre à l'import.
        string? erreur =
            string.IsNullOrWhiteSpace(prenom) ? "le prénom est obligatoire"
            : prenom.Length > 100 ? "le prénom ne doit pas dépasser 100 caractères"
            : string.IsNullOrWhiteSpace(nom) ? "le nom est obligatoire"
            : nom.Length > 100 ? "le nom ne doit pas dépasser 100 caractères"
            : string.IsNullOrWhiteSpace(matricule) ? "le matricule est obligatoire"
            : matricule.Length > 50 ? "le matricule ne doit pas dépasser 50 caractères"
            : lieuNaissance.Length > 100 ? "le lieu de naissance ne doit pas dépasser 100 caractères"
            : etablissementPrecedent.Length > 150 ? "l'établissement précédent ne doit pas dépasser 150 caractères"
            : null;

        var dateNaissance = default(DateTime);
        if (erreur is null)
        {
            if (!EssayerAnalyserDate(dateTexte, out dateNaissance))
            {
                erreur = "la date de naissance est invalide (formats acceptés : AAAA-MM-JJ, JJ/MM/AAAA, JJ-MM-AAAA, MM/JJ/AAAA)";
            }
            else
            {
                var aujourdHui = DateTime.Today;
                if (dateNaissance.Date > aujourdHui) erreur = "la date de naissance ne peut pas être dans le futur";
                else if (dateNaissance.Date < aujourdHui.AddYears(-100)) erreur = "cette date de naissance semble incorrecte";
            }
        }

        if (erreur is not null)
        {
            Resultats.Add(new ResultatLigneImportEleve(numeroLigne, nomAffiche, false, $"Échec : {erreur}."));
            NombreEchecs++;
            return;
        }

        var sexe = NormaliserSexe(sexeTexte);

        try
        {
            var eleveId = await _serviceEleves.CreerEleveAsync(
                new CreerEleveApiRequest(
                    matricule, prenom, nom, dateNaissance.Date, statutActifId, sexe,
                    string.IsNullOrWhiteSpace(lieuNaissance) ? null : lieuNaissance,
                    string.IsNullOrWhiteSpace(etablissementPrecedent) ? null : etablissementPrecedent),
                CancellationToken.None);

            var messageClasse = string.IsNullOrWhiteSpace(classeTexte)
                ? null
                : await AffecterClasseAsync(eleveId, classeTexte, classes, dateFinParAnnee);

            Resultats.Add(new ResultatLigneImportEleve(
                numeroLigne, nomAffiche, true, messageClasse is null ? "Importé avec succès." : $"Importé avec succès, {messageClasse}"));
            NombreReussis++;
        }
        catch (AppelApiEchoueException ex)
        {
            Resultats.Add(new ResultatLigneImportEleve(numeroLigne, nomAffiche, false, $"Échec : {ex.Message}"));
            NombreEchecs++;
        }
        catch (DomainException ex)
        {
            Resultats.Add(new ResultatLigneImportEleve(numeroLigne, nomAffiche, false, $"Échec : {ex.Message}"));
            NombreEchecs++;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            Resultats.Add(new ResultatLigneImportEleve(numeroLigne, nomAffiche, false, $"Échec : {TraducteurErreurs.VersMessageHumain(ex)}"));
            NombreEchecs++;
        }
        catch (DbUpdateException)
        {
            Resultats.Add(new ResultatLigneImportEleve(numeroLigne, nomAffiche, false, "Échec : ce numéro matricule est déjà utilisé."));
            NombreEchecs++;
        }
    }

    /// <summary>Affecte l'élève importé à la classe nommée <paramref name="classeTexte"/>
    /// (colonne "Classe" du CSV) — toujours un avertissement sur la ligne en
    /// cas de souci (classe introuvable, ou affectation refusée), jamais un
    /// échec de ligne : l'élève a déjà été créé avec succès au moment où
    /// cette méthode est appelée. Plusieurs classes portant le même nom
    /// (reconduites chaque année scolaire, constat réel) : résolu vers
    /// celle de l'année scolaire la plus récente (DateFin la plus tardive),
    /// même règle que StageViewModel.ChargerAsync (RAPPORT.md §48) — jamais
    /// une classe arbitraire.</summary>
    private async Task<string?> AffecterClasseAsync(
        Guid eleveId, string classeTexte, IReadOnlyList<ClasseApiDto> classes, IReadOnlyDictionary<Guid, DateTime> dateFinParAnnee)
    {
        var classeChoisie = classes
            .Where(c => string.Equals(c.Nom, classeTexte, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(c => dateFinParAnnee.GetValueOrDefault(c.AnneeScolaireId, DateTime.MinValue))
            .FirstOrDefault();

        if (classeChoisie is null)
            return $"mais aucune classe nommée « {classeTexte} » n'existe — faites l'affectation depuis « Nouvelle inscription ».";

        try
        {
            await _serviceInscriptions.CreerInscriptionAsync(
                new CreerInscriptionApiRequest(eleveId, classeChoisie.AnneeScolaireId, classeChoisie.Id, TypeInscriptionApi.Nouvelle),
                CancellationToken.None);
            return $"affecté à la classe « {classeChoisie.Nom} ».";
        }
        catch (AppelApiEchoueException ex)
        {
            return $"mais l'affectation à la classe a échoué : {ex.Message} — faites-le depuis « Nouvelle inscription ».";
        }
        catch (DomainException ex)
        {
            return $"mais l'affectation à la classe a échoué : {ex.Message} — faites-le depuis « Nouvelle inscription ».";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            return $"mais l'affectation à la classe a échoué : {TraducteurErreurs.VersMessageHumain(ex)} — faites-le depuis « Nouvelle inscription ».";
        }
    }

    /// <summary>Détecte le séparateur de colonnes réellement utilisé par le
    /// fichier (2026-10-19, constat réel : des fichiers exportés depuis
    /// Excel en "CSV (séparateur : point-virgule)" côtoient des exports en
    /// virgule ou en tabulation — un ';' codé en dur cassait l'alignement
    /// des colonnes dès la 1re ligne pour tous les autres). Compte les
    /// occurrences de chaque candidat dans l'en-tête et retient le plus
    /// fréquent ; ';' gagne les égalités (comportement historique préservé
    /// pour un fichier à une seule colonne).</summary>
    private static char DetecterSeparateur(string ligneEntete)
    {
        var candidats = new[] { ';', ',', '\t' };
        var meilleur = candidats[0];
        var meilleurCompte = -1;
        foreach (var c in candidats)
        {
            var compte = ligneEntete.Count(ch => ch == c);
            if (compte > meilleurCompte) { meilleur = c; meilleurCompte = compte; }
        }
        return meilleur;
    }

    /// <summary>Une "en-tête" n'est ignorée que si elle en est vraiment une —
    /// reconnue ici par l'échec du parsing de sa colonne Date de naissance
    /// (une vraie ligne de données a toujours une date valide à cette
    /// position). Corrige le constat réel d'un fichier "sans en-tête" dont
    /// la 1re ligne de données, une vraie élève, était silencieusement
    /// perdue par un Skip(1) systématique.</summary>
    private static bool PremiereLigneEstEnTete(string[] champsPremiereLigne)
    {
        var dateTexte = champsPremiereLigne.Length > 3 ? champsPremiereLigne[3].Trim() : string.Empty;
        return !EssayerAnalyserDate(dateTexte, out _);
    }

    private static readonly string[] FormatsDateJourMoisAnnee = ["yyyy-MM-dd", "dd/MM/yyyy", "dd-MM-yyyy"];
    private static readonly string[] FormatsDateMoisJourAnnee = ["MM/dd/yyyy"];

    /// <summary>Accepte AAAA-MM-JJ (ISO), JJ/MM/AAAA, JJ-MM-AAAA, et en
    /// dernier repli MM/JJ/AAAA (fichiers produits par un export anglophone)
    /// — le repli n'intervient que si aucun des formats jour-premier
    /// ci-dessus n'est valide (ex. "03/25/2012" : 25 n'est pas un mois
    /// valide, donc nécessairement MM/JJ/AAAA), jamais en cas d'ambiguïté
    /// réelle (où jour-premier reste prioritaire, convention locale).</summary>
    private static bool EssayerAnalyserDate(string texte, out DateTime date)
    {
        texte = texte.Trim();
        return DateTime.TryParseExact(texte, FormatsDateJourMoisAnnee, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
            || DateTime.TryParseExact(texte, FormatsDateMoisJourAnnee, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    /// <summary>Accepte les abréviations courantes en plus de Masculin/Féminin
    /// (2026-10-19, constat réel : des fichiers venant d'autres logiciels
    /// utilisent M/F, H/F, Homme/Femme ou Garçon/Fille) — toute autre valeur
    /// (y compris vide) reste "non renseigné", jamais un échec de ligne : le
    /// sexe n'est pas une colonne obligatoire.</summary>
    private static string? NormaliserSexe(string texte)
    {
        texte = texte.Trim();
        if (texte.Length == 0) return null;

        string[] masculins = ["M", "H", "Homme", "Garçon", "Masculin"];
        string[] feminins = ["F", "Femme", "Fille", "Féminin"];

        if (masculins.Any(v => texte.Equals(v, StringComparison.OrdinalIgnoreCase))) return "Masculin";
        if (feminins.Any(v => texte.Equals(v, StringComparison.OrdinalIgnoreCase))) return "Féminin";
        return null;
    }

    /// <summary>Décode le fichier reçu selon son BOM (UTF-8, UTF-16
    /// LE/BE) s'il en a un ; sinon tente l'UTF-8 strict puis, en cas
    /// d'octets invalides, se replie sur Windows-1252 (2026-10-19, constat
    /// réel : des fichiers exportés depuis Excel en "CSV" simple sont en
    /// ANSI/Windows-1252, pas en UTF-8 — un GetString forcé en UTF-8 ne
    /// lève pas d'exception mais corrompt silencieusement tous les
    /// caractères accentués).</summary>
    private static string DecoderContenu(byte[] contenu)
    {
        if (contenu.Length >= 3 && contenu[0] == 0xEF && contenu[1] == 0xBB && contenu[2] == 0xBF)
            return Encoding.UTF8.GetString(contenu, 3, contenu.Length - 3);
        if (contenu.Length >= 2 && contenu[0] == 0xFF && contenu[1] == 0xFE)
            return Encoding.Unicode.GetString(contenu, 2, contenu.Length - 2);
        if (contenu.Length >= 2 && contenu[0] == 0xFE && contenu[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(contenu, 2, contenu.Length - 2);

        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(contenu);
        }
        catch (DecoderFallbackException)
        {
            return DecoderWindows1252(contenu);
        }
    }

    /// <summary>Décodeur Windows-1252 manuel (évite une dépendance à
    /// System.Text.Encoding.CodePages pour ce seul repli) : chaque octet
    /// vaut directement son point de code Unicode, sauf la plage 0x80-0x9F
    /// (ponctuation typographique française courante : «, œ, €…) qui suit
    /// une table fixe propre à Windows-1252.</summary>
    private static string DecoderWindows1252(byte[] octets)
    {
        var plage80A9F = new[]
        {
            '€', '\u0081', '‚', 'ƒ', '„', '…', '†', '‡',
            'ˆ', '‰', 'Š', '‹', 'Œ', '\u008D', 'Ž', '\u008F',
            '\u0090', '‘', '’', '“', '”', '•', '–', '—',
            '˜', '™', 'š', '›', 'œ', '\u009D', 'ž', 'Ÿ',
        };
        var caracteres = new char[octets.Length];
        for (var i = 0; i < octets.Length; i++)
        {
            var b = octets[i];
            caracteres[i] = b is >= 0x80 and <= 0x9F ? plage80A9F[b - 0x80] : (char)b;
        }
        return new string(caracteres);
    }

    /// <summary>Découpe une ligne CSV en champs, en respectant les guillemets
    /// (nécessaire pour relire un fichier produit par "Exporter" : voir
    /// ElevesListeViewModel.ChamperCsv, qui échappe ';'/'"'/retour à la
    /// ligne — un simple Split(séparateur) romprait l'alignement des
    /// colonnes dès qu'un nom contiendrait le séparateur lui-même).</summary>
    private static string[] AnalyserLigneCsv(string ligne, char separateur)
    {
        var champs = new List<string>();
        var courant = new StringBuilder();
        var dansGuillemets = false;
        for (var i = 0; i < ligne.Length; i++)
        {
            var c = ligne[i];
            if (dansGuillemets)
            {
                if (c == '"')
                {
                    if (i + 1 < ligne.Length && ligne[i + 1] == '"') { courant.Append('"'); i++; }
                    else dansGuillemets = false;
                }
                else courant.Append(c);
            }
            else if (c == '"') dansGuillemets = true;
            else if (c == separateur) { champs.Add(courant.ToString()); courant.Clear(); }
            else courant.Append(c);
        }
        champs.Add(courant.ToString());
        return champs.ToArray();
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }

    /// <summary>Bouton "Fermer" affiché une fois <see cref="EstTermine"/> —
    /// nommé différemment d'Annuler pour refléter qu'à ce stade, l'import
    /// (réussi ou pas) a déjà eu lieu : il n'y a plus rien à annuler.</summary>
    [RelayCommand]
    private void Terminer() => Fermer(NombreReussis > 0);
}
