; Installateur Windows de GénieSchool (Inno Setup 6). Ne pas compiler à la main : passer par construire-installeur.ps1, qui publie le
; programme, écrit client.settings.json (adresse de l'Api) puis appelle ce script avec /DVersion=... /DPublication=...
;
; Règles (tour de sécurité, 2026-10-28) :
; - le programme va dans Program Files, où seul un administrateur écrit ;
; - les données (base chiffrée, poste.json, préférences, trousseau) vivent dans %LOCALAPPDATA%\GenieSoft, propre à chaque compte
;   Windows : l'installateur n'y écrit rien, l'application les crée au premier lancement (écran de rattachement) ;
; - le programme se lance toujours avec les droits de l'utilisateur, jamais en administrateur (runasoriginaluser).

#ifndef Version
  #error "Version manquante : lancer construire-installeur.ps1"
#endif
#ifndef Publication
  #error "Dossier de publication manquant : lancer construire-installeur.ps1"
#endif

#ifndef Guide
  #error "Guide PDF manquant : lancer construire-installeur.ps1"
#endif

#define NomApplication "GénieSchool"
#define Executable "GenieSoft.Client.Desktop.exe"

[Setup]
; Ne jamais changer AppId : c'est lui qui fait reconnaître une installation existante lors d'une mise à jour.
AppId={{DC7C49C9-5778-4D41-A90A-DC8E26A53876}
AppName={#NomApplication}
AppVersion={#Version}
AppVerName={#NomApplication} {#Version}
AppPublisher=GénieSoft
DefaultDirName={autopf}\{#NomApplication}
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
WizardStyle=modern
SetupIconFile=..\src\GenieSoft.Client\GenieSoft.Client.Desktop\icone-application.ico
UninstallDisplayIcon={app}\{#Executable}
UninstallDisplayName={#NomApplication}
OutputDir=sortie
OutputBaseFilename=GenieSchool-Installation-{#Version}
Compression=lzma2/ultra64
SolidCompression=yes
; Mise à jour : ferme l'application si elle tourne, plutôt que d'échouer sur un fichier verrouillé.
CloseApplications=yes
RestartApplications=no
#ifdef OutilSignature
SignTool=signature
SignedUninstaller=yes
#endif

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "bureau"; Description: "Créer un raccourci sur le bureau"; GroupDescription: "Raccourcis :"

[Files]
Source: "{#Publication}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Guide}"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; Une version précédente peut avoir laissé des fichiers qui n'existent plus dans celle-ci.
Type: filesandordirs; Name: "{app}\*.dll"

[Icons]
Name: "{autoprograms}\{#NomApplication}"; Filename: "{app}\{#Executable}"
Name: "{autoprograms}\Guide d'utilisation {#NomApplication}"; Filename: "{app}\Guide-utilisation-GenieSchool.pdf"
Name: "{autodesktop}\{#NomApplication}"; Filename: "{app}\{#Executable}"; Tasks: bureau

[Run]
Filename: "{app}\{#Executable}"; Description: "Lancer {#NomApplication}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
const
  QuestionDonnees =
    'Supprimer aussi les données de GénieSchool de ce compte Windows ?' + #13#10#13#10 +
    'Base locale (élèves, notes, paiements…), rattachement à l''école et préférences.' + #13#10 +
    'Ce qui a déjà été synchronisé reste sur le serveur ; ce qui ne l''a pas été sera perdu.' + #13#10#13#10 +
    'Choisissez « Non » pour réinstaller plus tard en gardant les données.';

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Dossier: String;
begin
  if CurUninstallStep <> usPostUninstall then
    exit;
  Dossier := ExpandConstant('{localappdata}\GenieSoft');
  if not DirExists(Dossier) or UninstallSilent then
    exit;
  if MsgBox(QuestionDonnees, mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
    DelTree(Dossier, True, True, True);
end;
