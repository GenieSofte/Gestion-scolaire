#Requires -Version 7.0
<#
Construit l'installateur Windows de GénieSchool : installeur\sortie\GenieSchool-Installation-<version>.exe

À lancer sur Windows, depuis la racine du dépôt ou ce dossier :
    powershell -ExecutionPolicy Bypass -File installeur\construire-installeur.ps1
    powershell -ExecutionPolicy Bypass -File installeur\construire-installeur.ps1 -ApiBaseUrl https://api.exemple.com

Prérequis : SDK .NET 10, Inno Setup 6 (https://jrsoftware.org/isdl.php).
La version vient de <Version> dans GenieSoft.Client.Desktop.csproj : l'augmenter avant chaque livraison.
Signature : -CertificatPfx chemin\certificat.pfx ; mot de passe dans la variable d'environnement GENIESOFT_CERTIFICAT_MDP
(ou -MotDePasseCertificat, déconseillé : il reste dans l'historique). Signtool du SDK Windows requis.
-Production (Travail 14a) : refuse de construire sans certificat, et écrit version-poste.json (version, empreinte SHA-256,
version minimale) à publier avec l'installateur pour la mise à jour automatique (Travail 14b).
#>
param(
    [string]$ApiBaseUrl = "https://gestion-scolaire-api-gs5p.onrender.com",
    [string]$Iscc = "",
    [string]$CertificatPfx = "",
    [string]$MotDePasseCertificat = "",
    [switch]$Production,
    [string]$VersionMinimale = "",
    [string]$AdresseTelechargement = "",
    # Audit S2 : clé privée qui signe la version (créée par scripts/production/creer-cle-mise-a-jour.sh) ; phrase dans GENIESOFT_CLE_MAJ_MDP.
    [string]$CleMiseAJour = ""
)
if (-not $MotDePasseCertificat) { $MotDePasseCertificat = $env:GENIESOFT_CERTIFICAT_MDP }
# Audit S2 : en production, la signature GenieSoft est obligatoire ; le certificat Authenticode (payant) devient facultatif
# (sans lui, Windows affiche « Windows a protégé votre ordinateur » à la PREMIÈRE installation seulement).
if ($Production -and -not $CleMiseAJour) { throw "Production : indiquez la clé de signature des mises à jour (-CleMiseAJour chemin\cle-mise-a-jour.pem)." }
if ($Production -and -not $env:GENIESOFT_CLE_MAJ_MDP) { throw "Production : la phrase de la clé de signature manque (variable GENIESOFT_CLE_MAJ_MDP)." }
if ($Production -and -not $CertificatPfx) { Write-Warning "Installateur sans certificat Authenticode : Windows avertira à la première installation (les mises à jour restent protégées par la signature GenieSoft)." }

$ErrorActionPreference = "Stop"
$racine = Split-Path -Parent $PSScriptRoot
$projet = Join-Path $racine "src\GenieSoft.Client\GenieSoft.Client.Desktop\GenieSoft.Client.Desktop.csproj"
$sortie = Join-Path $PSScriptRoot "sortie"
$publication = Join-Path $sortie "publication"

# Même règle que ConfigurationClient : le programme refuserait de démarrer avec une adresse non chiffrée.
if (-not $ApiBaseUrl.StartsWith("https://")) { throw "L'adresse de l'Api doit commencer par https:// : $ApiBaseUrl" }

if (-not $Iscc) {
    $Iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $Iscc) { throw "Inno Setup 6 introuvable : l'installer, ou passer -Iscc chemin\ISCC.exe" }
}

# Guide d'utilisation en PDF : produit sous Linux par generer-guide-pdf.sh (pandoc + Chrome), committé avec son empreinte.
$guide = Join-Path $PSScriptRoot "Guide-utilisation-GenieSchool.pdf"
if (-not (Test-Path $guide)) { throw "Guide PDF manquant : lancer installeur/generer-guide-pdf.sh" }
$texteGuide = [IO.File]::ReadAllText((Join-Path $racine "src\GenieSoft.Client\GenieSoft.Client\Aide\guide-utilisation.md")).Replace("`r", "")
$empreinte = -join ([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($texteGuide)) | ForEach-Object { $_.ToString("x2") })
if ($empreinte -ne (Get-Content (Join-Path $PSScriptRoot "Guide-utilisation-GenieSchool.empreinte") -ErrorAction SilentlyContinue)) {
    Write-Warning "Le guide a changé depuis la dernière production du PDF : relancer installeur/generer-guide-pdf.sh puis committer le PDF."
}

$version = (& dotnet msbuild $projet -getProperty:Version).Trim()
if ($LASTEXITCODE -ne 0 -or -not $version) { throw "Version introuvable dans $projet" }

Write-Host "== Publication de GénieSchool $version (Windows x64, sans .NET à installer sur le poste)"
if (Test-Path $publication) { Remove-Item $publication -Recurse -Force }
& dotnet publish $projet -c Release -r win-x64 --self-contained true -o $publication
if ($LASTEXITCODE -ne 0) { throw "Échec de la publication" }

# Travail 14c : le service de mise à jour, publié à part dans publication\service (installé seulement si l'option est cochée).
$projetService = Join-Path $racine "src\GenieSoft.MiseAJour.Service\GenieSoft.MiseAJour.Service.csproj"
& dotnet publish $projetService -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o (Join-Path $publication "service")
if ($LASTEXITCODE -ne 0) { throw "Échec de la publication du service de mise à jour" }

# Rien d'un poste de développement ne doit partir chez les écoles.
Get-ChildItem $publication -Recurse -Include "geniesoft-local.db*", "poste.json", "preferences.json", "cle-base-locale*.dat", "session-persistante*.dat" |
    Remove-Item -Force
Get-ChildItem $publication -Directory -Recurse -Include "cles-*", "journaux-plantage" | Remove-Item -Recurse -Force

# Seul réglage livré : l'adresse de l'Api. L'école est choisie au premier lancement (code de rattachement).
@{ ApiBaseUrl = $ApiBaseUrl } | ConvertTo-Json | Set-Content -Path (Join-Path $publication "client.settings.json") -Encoding UTF8

$arguments = @("/DVersion=$version", "/DPublication=$publication", "/DGuide=$guide")
if ($CertificatPfx) {
    $signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" | Sort-Object FullName -Descending | Select-Object -First 1
    if (-not $signtool) { throw "signtool.exe introuvable (SDK Windows)" }
    # Pour Inno Setup, $q vaut un guillemet et $f le fichier à signer (programme de désinstallation et installateur).
    $commande = "`$q$($signtool.FullName)`$q sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /f `$q$CertificatPfx`$q /p `$q$MotDePasseCertificat`$q `$f"
    $arguments += @("/DOutilSignature", "/Ssignature=$commande")
    & $signtool.FullName sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /f $CertificatPfx /p $MotDePasseCertificat (Join-Path $publication "GenieSoft.Client.Desktop.exe") (Join-Path $publication "service\GenieSoft.MiseAJour.Service.exe")
    if ($LASTEXITCODE -ne 0) { throw "Échec de la signature du programme" }
}

Write-Host "== Construction de l'installateur"
& $Iscc @arguments (Join-Path $PSScriptRoot "GenieSchool.iss")
if ($LASTEXITCODE -ne 0) { throw "Échec d'Inno Setup" }

$installateur = Join-Path $sortie "GenieSchool-Installation-$version.exe"
Write-Host "== Prêt : $installateur"

if ($Production) {
    # Travail 14b : ce que GET /api/version-poste annonce. À recopier dans la configuration du serveur (section VersionPoste).
    $sha = (Get-FileHash $installateur -Algorithm SHA256).Hash.ToLowerInvariant()
    if (-not $VersionMinimale) { $VersionMinimale = $version }
    # Audit S2 : signature ECDSA P-256 de « GenieSoft-MAJ|version|EMPREINTE », même message que SignatureMiseAJour.Message.
    $cle = [System.Security.Cryptography.ECDsa]::Create()
    try {
        $cle.ImportFromEncryptedPem((Get-Content -Raw $CleMiseAJour), $env:GENIESOFT_CLE_MAJ_MDP)
        $message = [System.Text.Encoding]::UTF8.GetBytes("GenieSoft-MAJ|$version|$($sha.ToUpperInvariant())")
        $signature = [Convert]::ToBase64String($cle.SignData($message, [System.Security.Cryptography.HashAlgorithmName]::SHA256))
    } finally { $cle.Dispose() }
    $publiqueCompilee = Select-String -Path (Join-Path $racine "src\GenieSoft.MiseAJour.Service\SignatureMiseAJour.cs") -Pattern 'ClePublique = "([^"]+)"'
    if (-not $publiqueCompilee) { throw "La clé publique n'est pas dans SignatureMiseAJour.cs : lancez creer-cle-mise-a-jour.sh, puis reconstruisez." }
    @{ VersionPoste = @{ Derniere = $version; Minimale = $VersionMinimale; Empreinte = $sha; Adresse = $AdresseTelechargement; Signature = $signature } } |
        ConvertTo-Json -Depth 3 | Set-Content -Path (Join-Path $sortie "version-poste.json") -Encoding UTF8
    Write-Host "== Empreinte SHA-256 : $sha (écrite dans version-poste.json)"
}
