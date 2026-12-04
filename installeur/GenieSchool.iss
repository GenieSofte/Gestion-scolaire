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
; Travail 14c : recommandé dans les écoles où le secrétariat n'a pas les droits administrateur.
Name: "service"; Description: "Installer le service de mise à jour (les nouvelles versions s'installent ensuite sans mot de passe administrateur)"; GroupDescription: "Mises à jour :"; Flags: unchecked

[Files]
Source: "{#Publication}\*"; DestDir: "{app}"; Excludes: "*.pdb,service\*"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Publication}\service\*"; DestDir: "{app}\service"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs; Tasks: service
Source: "{#Guide}"; DestDir: "{app}"; Flags: ignoreversion

[UninstallRun]
Filename: "{sys}\sc.exe"; Parameters: "stop GenieSoftMiseAJour"; Flags: runhidden; RunOnceId: "ArretService"
Filename: "{sys}\sc.exe"; Parameters: "delete GenieSoftMiseAJour"; Flags: runhidden; RunOnceId: "SuppressionService"

[InstallDelete]
; Travail 14a : tout l'ancien programme part, sous-dossiers compris (runtimes\…), pour ne laisser aucun fichier d'une version
; précédente. Seul {app} est touché : les données (%LOCALAPPDATA%\GenieSoft) ne sont jamais concernées.
Type: filesandordirs; Name: "{app}\*"

[Icons]
Name: "{autoprograms}\{#NomApplication}"; Filename: "{app}\{#Executable}"
Name: "{autoprograms}\Guide d'utilisation {#NomApplication}"; Filename: "{app}\Guide-utilisation-GenieSchool.pdf"
Name: "{autodesktop}\{#NomApplication}"; Filename: "{app}\{#Executable}"; Tasks: bureau

[Run]
; Travail 14c : service sous le compte système, démarrage automatique. Créé une seule fois ; une mise à jour le remplace.
Filename: "{sys}\sc.exe"; Parameters: "create GenieSoftMiseAJour binPath= ""{app}\service\GenieSoft.MiseAJour.Service.exe"" start= auto DisplayName= ""GénieSchool - mise à jour"""; Flags: runhidden; Tasks: service
Filename: "{sys}\sc.exe"; Parameters: "description GenieSoftMiseAJour ""Installe les nouvelles versions signées de GénieSchool annoncées par le serveur."""; Flags: runhidden; Tasks: service
Filename: "{sys}\sc.exe"; Parameters: "start GenieSoftMiseAJour"; Flags: runhidden; Tasks: service
Filename: "{app}\{#Executable}"; Description: "Lancer {#NomApplication}"; Flags: nowait postinstall skipifsilent runasoriginaluser
; Travail 14b : mise à jour silencieuse lancée par le logiciel lui-même (/RELANCER) : il se rouvre ensuite tout seul.
Filename: "{app}\{#Executable}"; Parameters: "--apres-mise-a-jour"; Flags: nowait runasoriginaluser; Check: RelancerApresMiseAJour

[Code]
const
  CleDesinstallation = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{DC7C49C9-5778-4D41-A90A-DC8E26A53876}_is1';

{ Travail 14a : compare deux versions « 1.4.0 » champ par champ. Renvoie <0, 0 ou >0. }
function ChampVersion(var Reste: String): Integer;
var
  Position: Integer;
begin
  Position := Pos('.', Reste);
  if Position = 0 then
  begin
    Result := StrToIntDef(Reste, 0);
    Reste := '';
  end
  else
  begin
    Result := StrToIntDef(Copy(Reste, 1, Position - 1), 0);
    Delete(Reste, 1, Position);
  end;
end;

function ComparerVersions(A, B: String): Integer;
var
  I, ChampA, ChampB: Integer;
begin
  Result := 0;
  for I := 1 to 4 do
  begin
    ChampA := ChampVersion(A);
    ChampB := ChampVersion(B);
    if ChampA <> ChampB then
    begin
      Result := ChampA - ChampB;
      exit;
    end;
  end;
end;

{ Travail 14a : jamais une version plus ancienne par-dessus une plus récente (elle ouvrirait une base déjà au nouveau format). }
function InitializeSetup(): Boolean;
var
  Installee: String;
begin
  Result := True;
  if not RegQueryStringValue(HKLM, CleDesinstallation, 'DisplayVersion', Installee) then
    exit;
  if ComparerVersions(Installee, '{#Version}') > 0 then
  begin
    Log('Version installée ' + Installee + ' plus récente que {#Version} : installation annulée.');
    if not WizardSilent then
      MsgBox('Une version plus récente (' + Installee + ') est déjà installée.' + #13#10 +
        'Installation annulée, rien n''a été modifié.', mbError, MB_OK);
    Result := False;
  end;
end;

{ Travail 14c : le service tient son .exe ouvert ; on l'arrête avant de remplacer les fichiers (il redémarre en fin d'installation). }
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\sc.exe'), 'stop GenieSoftMiseAJour', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Result := '';
end;

function RelancerApresMiseAJour(): Boolean;
begin
  Result := WizardSilent and (Pos('/RELANCER', UpperCase(GetCmdTail)) > 0);
end;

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
