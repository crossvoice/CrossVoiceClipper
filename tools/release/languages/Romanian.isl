; *** Inno Setup version 6.5.0+ Romanian messages, translated from Default.isl for CrossVoice Clipper ***
;
; To download user-contributed translations of this file, go to:
;   https://jrsoftware.org/files/istrans/
;
; Note: When translating this text, do not add periods (.) to the end of
; messages that didn't have them already, because on those messages Inno
; Setup adds the periods automatically (appending a period would result in
; two periods being displayed).

[LangOptions]
; The following three entries are very important. Be sure to read and
; understand the '[LangOptions] section' topic in the help file.
LanguageName=Română
LanguageID=$0418
; LanguageCodePage should always be set if possible, even if this file is Unicode
; For English it's set to zero anyway because English only uses ASCII characters
LanguageCodePage=0
; If the language you are translating to requires special font faces or
; sizes, uncomment any of the following entries and change them accordingly.
;DialogFontName=
;DialogFontSize=9
;DialogFontBaseScaleWidth=7
;DialogFontBaseScaleHeight=15
;WelcomeFontName=Segoe UI
;WelcomeFontSize=14

[Messages]

; *** Application titles
SetupAppTitle=Instalare
SetupWindowTitle=Instalare - %1
UninstallAppTitle=Dezinstalare
UninstallAppFullTitle=Dezinstalare %1

; *** Misc. common
InformationTitle=Informații
ConfirmTitle=Confirmare
ErrorTitle=Eroare

; *** SetupLdr messages
SetupLdrStartupMessage=Se va instala %1. Vrei să continui?
LdrCannotCreateTemp=Nu se poate crea un fișier temporar. Instalarea a fost întreruptă
LdrCannotExecTemp=Nu se poate executa fișierul din folderul temporar. Instalarea a fost întreruptă
HelpTextNote=

; *** Startup error messages
LastErrorMessage=%1.%n%nEroare %2: %3
SetupFileMissing=Fișierul %1 lipsește din folderul de instalare. Corectează problema sau obține o copie nouă a programului.
SetupFileCorrupt=Fișierele de instalare sunt deteriorate. Obține o copie nouă a programului.
SetupFileCorruptOrWrongVer=Fișierele de instalare sunt deteriorate sau incompatibile cu această versiune a programului de instalare. Corectează problema sau obține o copie nouă a programului.
InvalidParameter=În linia de comandă a fost transmis un parametru nevalid:%n%n%1
SetupAlreadyRunning=Programul de instalare rulează deja.
WindowsVersionNotSupported=Acest program nu acceptă versiunea de Windows care rulează pe computerul tău.
WindowsServicePackRequired=Acest program necesită %1 Service Pack %2 sau o versiune ulterioară.
NotOnThisPlatform=Acest program nu va rula pe %1.
OnlyOnThisPlatform=Acest program trebuie rulat pe %1.
OnlyOnTheseArchitectures=Acest program poate fi instalat doar pe versiunile de Windows proiectate pentru următoarele arhitecturi de procesor:%n%n%1
WinVersionTooLowError=Acest program necesită %1 versiunea %2 sau o versiune ulterioară.
WinVersionTooHighError=Acest program nu poate fi instalat pe %1 versiunea %2 sau o versiune ulterioară.
AdminPrivilegesRequired=Trebuie să fii conectat ca administrator pentru a instala acest program.
PowerUserPrivilegesRequired=Trebuie să fii conectat ca administrator sau ca membru al grupului Power Users pentru a instala acest program.
SetupAppRunningError=Programul de instalare a detectat că %1 rulează în acest moment.%n%nÎnchide acum toate instanțele sale, apoi fă clic pe OK pentru a continua sau pe Anulare pentru a ieși.
UninstallAppRunningError=Programul de dezinstalare a detectat că %1 rulează în acest moment.%n%nÎnchide acum toate instanțele sale, apoi fă clic pe OK pentru a continua sau pe Anulare pentru a ieși.

; *** Startup questions
PrivilegesRequiredOverrideTitle=Selectează modul de instalare
PrivilegesRequiredOverrideInstruction=Selectează modul de instalare
PrivilegesRequiredOverrideText1=%1 poate fi instalat pentru toți utilizatorii (necesită privilegii de administrator) sau doar pentru tine.
PrivilegesRequiredOverrideText2=%1 poate fi instalat doar pentru tine sau pentru toți utilizatorii (necesită privilegii de administrator).
PrivilegesRequiredOverrideAllUsers=Instalează pentru &toți utilizatorii
PrivilegesRequiredOverrideAllUsersRecommended=Instalează pentru &toți utilizatorii (recomandat)
PrivilegesRequiredOverrideCurrentUser=Instalează doar pentru &mine
PrivilegesRequiredOverrideCurrentUserRecommended=Instalează doar pentru &mine (recomandat)

; *** Misc. errors
ErrorCreatingDir=Programul de instalare nu a putut crea folderul „%1”
ErrorTooManyFilesInDir=Nu se poate crea un fișier în folderul „%1”, deoarece conține prea multe fișiere

; *** Setup common messages
ExitSetupTitle=Ieșire din instalare
ExitSetupMessage=Instalarea nu este finalizată. Dacă ieși acum, programul nu va fi instalat.%n%nPoți rula din nou programul de instalare altă dată pentru a finaliza instalarea.%n%nIeși din instalare?
AboutSetupMenuItem=&Despre programul de instalare...
AboutSetupTitle=Despre programul de instalare
AboutSetupMessage=%1 versiunea %2%n%3%n%nPagina web pentru %1:%n%4
AboutSetupNote=
TranslatorNote=

; *** Buttons
ButtonBack=< Î&napoi
ButtonNext=&Următorul >
ButtonInstall=&Instalare
ButtonOK=OK
ButtonCancel=Anulare
ButtonYes=&Da
ButtonYesToAll=Da la &toate
ButtonNo=&Nu
ButtonNoToAll=N&u la toate
ButtonFinish=&Terminare
ButtonBrowse=&Răsfoire...
ButtonWizardBrowse=Ră&sfoire...
ButtonNewFolder=&Creează un folder nou

; *** "Select Language" dialog messages
SelectLanguageTitle=Selectează limba de instalare
SelectLanguageLabel=Selectează limba pe care vrei să o folosești în timpul instalării.

; *** Common wizard text
ClickNext=Fă clic pe Următorul pentru a continua sau pe Anulare pentru a ieși din instalare.
BeveledLabel=
BrowseDialogTitle=Răsfoire după folder
BrowseDialogLabel=Selectează un folder din lista de mai jos, apoi fă clic pe OK.
NewFolderName=Folder nou

; *** "Welcome" wizard page
WelcomeLabel1=Bun venit în expertul de instalare [name]
WelcomeLabel2=Se va instala [name/ver] pe computerul tău.%n%nÎți recomandăm să închizi toate celelalte aplicații înainte de a continua.

; *** "Password" wizard page
WizardPassword=Parolă
PasswordLabel1=Această instalare este protejată prin parolă.
PasswordLabel3=Introdu parola, apoi fă clic pe Următorul pentru a continua. Parolele țin cont de literele mari și mici.
PasswordEditLabel=&Parolă:
IncorrectPassword=Parola introdusă nu este corectă. Încearcă din nou.

; *** "License Agreement" wizard page
WizardLicense=Acord de licență
LicenseLabel=Citește următoarele informații importante înainte de a continua.
LicenseLabel3=Citește următorul acord de licență. Trebuie să accepți termenii acestui acord înainte de a continua instalarea.
LicenseAccepted=&Accept acordul
LicenseNotAccepted=&Nu accept acordul

; *** "Information" wizard pages
WizardInfoBefore=Informații
InfoBeforeLabel=Citește următoarele informații importante înainte de a continua.
InfoBeforeClickLabel=Când ești gata să continui instalarea, fă clic pe Următorul.
WizardInfoAfter=Informații
InfoAfterLabel=Citește următoarele informații importante înainte de a continua.
InfoAfterClickLabel=Când ești gata să continui instalarea, fă clic pe Următorul.

; *** "User Information" wizard page
WizardUserInfo=Informații despre utilizator
UserInfoDesc=Introdu informațiile tale.
UserInfoName=Nume &utilizator:
UserInfoOrg=&Organizație:
UserInfoSerial=Număr de &serie:
UserInfoNameRequired=Trebuie să introduci un nume.

; *** "Select Destination Location" wizard page
WizardSelectDir=Selectează locația de destinație
SelectDirDesc=Unde vrei să fie instalat [name]?
SelectDirLabel3=Programul de instalare va instala [name] în următorul folder.
SelectDirBrowseLabel=Pentru a continua, fă clic pe Următorul. Dacă vrei să selectezi alt folder, fă clic pe Răsfoire.
DiskSpaceGBLabel=Sunt necesari cel puțin [gb] GB de spațiu liber pe disc.
DiskSpaceMBLabel=Sunt necesari cel puțin [mb] MB de spațiu liber pe disc.
CannotInstallToNetworkDrive=Programul de instalare nu poate instala pe o unitate de rețea.
CannotInstallToUNCPath=Programul de instalare nu poate instala într-o cale UNC.
InvalidPath=Trebuie să introduci o cale completă, cu litera unității; de exemplu:%n%nC:\APP%n%nsau o cale UNC de forma:%n%n\\server\share
InvalidDrive=Unitatea sau partajarea UNC selectată nu există sau nu este accesibilă. Selectează alta.
DiskSpaceWarningTitle=Spațiu insuficient pe disc
DiskSpaceWarning=Programul de instalare necesită cel puțin %1 KB de spațiu liber pentru instalare, dar unitatea selectată are disponibili doar %2 KB.%n%nVrei să continui oricum?
DirNameTooLong=Numele folderului sau calea sunt prea lungi.
InvalidDirName=Numele folderului nu este valid.
BadDirName32=Numele folderelor nu pot conține niciunul dintre următoarele caractere:%n%n%1
DirExistsTitle=Folderul există
DirExists=Folderul:%n%n%1%n%nexistă deja. Vrei să instalezi oricum în acest folder?
DirDoesntExistTitle=Folderul nu există
DirDoesntExist=Folderul:%n%n%1%n%nnu există. Vrei să fie creat?

; *** "Select Components" wizard page
WizardSelectComponents=Selectează componentele
SelectComponentsDesc=Ce componente vrei să fie instalate?
SelectComponentsLabel2=Selectează componentele pe care vrei să le instalezi; debifează componentele pe care nu vrei să le instalezi. Fă clic pe Următorul când ești gata să continui.
FullInstallation=Instalare completă
; if possible don't translate 'Compact' as 'Minimal' (I mean 'Minimal' in your language)
CompactInstallation=Instalare compactă
CustomInstallation=Instalare personalizată
NoUninstallWarningTitle=Componentele există
NoUninstallWarning=Programul de instalare a detectat că următoarele componente sunt deja instalate pe computerul tău:%n%n%1%n%nDeselectarea acestor componente nu le va dezinstala.%n%nVrei să continui oricum?
ComponentSize1=%1 KB
ComponentSize2=%1 MB
ComponentsDiskSpaceGBLabel=Selecția curentă necesită cel puțin [gb] GB de spațiu pe disc.
ComponentsDiskSpaceMBLabel=Selecția curentă necesită cel puțin [mb] MB de spațiu pe disc.

; *** "Select Additional Tasks" wizard page
WizardSelectTasks=Selectează activitățile suplimentare
SelectTasksDesc=Ce activități suplimentare vrei să fie efectuate?
SelectTasksLabel2=Selectează activitățile suplimentare pe care vrei să le efectueze programul de instalare în timp ce instalează [name], apoi fă clic pe Următorul.

; *** "Select Start Menu Folder" wizard page
WizardSelectProgramGroup=Selectează folderul din meniul Start
SelectStartMenuFolderDesc=Unde vrei să plaseze programul de instalare comenzile rapide ale programului?
SelectStartMenuFolderLabel3=Programul de instalare va crea comenzile rapide ale programului în următorul folder din meniul Start.
SelectStartMenuFolderBrowseLabel=Pentru a continua, fă clic pe Următorul. Dacă vrei să selectezi alt folder, fă clic pe Răsfoire.
MustEnterGroupName=Trebuie să introduci un nume de folder.
GroupNameTooLong=Numele folderului sau calea sunt prea lungi.
InvalidGroupName=Numele folderului nu este valid.
BadGroupName=Numele folderului nu poate conține niciunul dintre următoarele caractere:%n%n%1
NoProgramGroupCheck2=&Nu crea un folder în meniul Start

; *** "Ready to Install" wizard page
WizardReady=Gata de instalare
ReadyLabel1=Programul de instalare este gata să înceapă instalarea [name] pe computerul tău.
ReadyLabel2a=Fă clic pe Instalare pentru a continua instalarea sau pe Înapoi dacă vrei să revezi sau să modifici setările.
ReadyLabel2b=Fă clic pe Instalare pentru a continua instalarea.
ReadyMemoUserInfo=Informații despre utilizator:
ReadyMemoDir=Locația de destinație:
ReadyMemoType=Tipul instalării:
ReadyMemoComponents=Componente selectate:
ReadyMemoGroup=Folderul din meniul Start:
ReadyMemoTasks=Activități suplimentare:

; *** TDownloadWizardPage wizard page and DownloadTemporaryFile
DownloadingLabel2=Se descarcă fișierele...
ButtonStopDownload=&Oprește descărcarea
StopDownload=Sigur vrei să oprești descărcarea?
ErrorDownloadAborted=Descărcarea a fost întreruptă
ErrorDownloadFailed=Descărcarea nu a reușit: %1 %2
ErrorDownloadSizeFailed=Obținerea dimensiunii nu a reușit: %1 %2
ErrorProgress=Progres nevalid: %1 din %2
ErrorFileSize=Dimensiune de fișier nevalidă: se aștepta %1, s-a găsit %2

; *** TExtractionWizardPage wizard page and ExtractArchive
ExtractingLabel=Se extrag fișierele...
ButtonStopExtraction=&Oprește extragerea
StopExtraction=Sigur vrei să oprești extragerea?
ErrorExtractionAborted=Extragerea a fost întreruptă
ErrorExtractionFailed=Extragerea nu a reușit: %1

; *** Archive extraction failure details
ArchiveIncorrectPassword=Parola este incorectă
ArchiveIsCorrupted=Arhiva este deteriorată
ArchiveUnsupportedFormat=Formatul arhivei nu este acceptat

; *** "Preparing to Install" wizard page
WizardPreparing=Se pregătește instalarea
PreparingDesc=Programul de instalare se pregătește să instaleze [name] pe computerul tău.
PreviousInstallNotCompleted=Instalarea/eliminarea unui program anterior nu a fost finalizată. Va trebui să repornești computerul pentru a finaliza acea instalare.%n%nDupă repornirea computerului, rulează din nou programul de instalare pentru a finaliza instalarea [name].
CannotContinue=Programul de instalare nu poate continua. Fă clic pe Anulare pentru a ieși.
ApplicationsFound=Următoarele aplicații folosesc fișiere care trebuie actualizate de programul de instalare. Îți recomandăm să permiți programului de instalare să închidă automat aceste aplicații.
ApplicationsFound2=Următoarele aplicații folosesc fișiere care trebuie actualizate de programul de instalare. Îți recomandăm să permiți programului de instalare să închidă automat aceste aplicații. După finalizarea instalării, programul de instalare va încerca să repornească aplicațiile.
CloseApplications=Închide &automat aplicațiile
DontCloseApplications=&Nu închide aplicațiile
ErrorCloseApplications=Programul de instalare nu a putut închide automat toate aplicațiile. Îți recomandăm să închizi toate aplicațiile care folosesc fișiere ce trebuie actualizate de programul de instalare înainte de a continua.
PrepareToInstallNeedsRestart=Programul de instalare trebuie să repornească computerul. După repornirea computerului, rulează din nou programul de instalare pentru a finaliza instalarea [name].%n%nVrei să repornești acum?

; *** "Installing" wizard page
WizardInstalling=Se instalează
InstallingLabel=Așteaptă cât timp programul de instalare instalează [name] pe computerul tău.

; *** "Setup Completed" wizard page
FinishedHeadingLabel=Se finalizează expertul de instalare [name]
FinishedLabelNoIcons=Programul de instalare a terminat instalarea [name] pe computerul tău.
FinishedLabel=Programul de instalare a terminat instalarea [name] pe computerul tău. Poți lansa aplicația selectând comenzile rapide instalate.
ClickFinish=Fă clic pe Terminare pentru a ieși din instalare.
FinishedRestartLabel=Pentru a finaliza instalarea [name], programul de instalare trebuie să repornească computerul. Vrei să repornești acum?
FinishedRestartMessage=Pentru a finaliza instalarea [name], programul de instalare trebuie să repornească computerul.%n%nVrei să repornești acum?
ShowReadmeCheck=Da, vreau să văd fișierul README
YesRadio=&Da, repornește computerul acum
NoRadio=&Nu, voi reporni computerul mai târziu
; used for example as 'Run MyProg.exe'
RunEntryExec=Rulează %1
; used for example as 'View Readme.txt'
RunEntryShellExec=Vezi %1

; *** "Setup Needs the Next Disk" stuff
ChangeDiskTitle=Programul de instalare are nevoie de discul următor
SelectDiskLabel2=Introdu discul %1 și fă clic pe OK.%n%nDacă fișierele de pe acest disc se află în alt folder decât cel afișat mai jos, introdu calea corectă sau fă clic pe Răsfoire.
PathLabel=&Cale:
FileNotInDir2=Fișierul „%1” nu a fost găsit în „%2”. Introdu discul corect sau selectează alt folder.
SelectDirectoryLabel=Specifică locația discului următor.

; *** Installation phase messages
SetupAborted=Instalarea nu a fost finalizată.%n%nCorectează problema și rulează din nou programul de instalare.
AbortRetryIgnoreSelectAction=Selectează acțiunea
AbortRetryIgnoreRetry=Încearcă &din nou
AbortRetryIgnoreIgnore=&Ignoră eroarea și continuă
AbortRetryIgnoreCancel=Anulează instalarea
RetryCancelSelectAction=Selectează acțiunea
RetryCancelRetry=Încearcă &din nou
RetryCancelCancel=Anulare

; *** Installation status messages
StatusClosingApplications=Se închid aplicațiile...
StatusCreateDirs=Se creează folderele...
StatusExtractFiles=Se extrag fișierele...
StatusDownloadFiles=Se descarcă fișierele...
StatusCreateIcons=Se creează comenzile rapide...
StatusCreateIniEntries=Se creează intrările INI...
StatusCreateRegistryEntries=Se creează intrările de registry...
StatusRegisterFiles=Se înregistrează fișierele...
StatusSavingUninstall=Se salvează informațiile de dezinstalare...
StatusRunProgram=Se finalizează instalarea...
StatusRestartingApplications=Se repornesc aplicațiile...
StatusRollback=Se anulează modificările...

; *** Misc. errors
ErrorInternal2=Eroare internă: %1
ErrorFunctionFailedNoCode=%1 nu a reușit
ErrorFunctionFailed=%1 nu a reușit; codul %2
ErrorFunctionFailedWithMessage=%1 nu a reușit; codul %2.%n%3
ErrorExecutingProgram=Nu se poate executa fișierul:%n%1

; *** Registry errors
ErrorRegOpenKey=Eroare la deschiderea cheii de registry:%n%1\%2
ErrorRegCreateKey=Eroare la crearea cheii de registry:%n%1\%2
ErrorRegWriteKey=Eroare la scrierea în cheia de registry:%n%1\%2

; *** INI errors
ErrorIniEntry=Eroare la crearea intrării INI în fișierul „%1”.

; *** File copying errors
FileAbortRetryIgnoreSkipNotRecommended=&Omite acest fișier (nerecomandat)
FileAbortRetryIgnoreIgnoreNotRecommended=&Ignoră eroarea și continuă (nerecomandat)
SourceIsCorrupted=Fișierul sursă este deteriorat
SourceDoesntExist=Fișierul sursă „%1” nu există
SourceVerificationFailed=Verificarea fișierului sursă nu a reușit: %1
VerificationSignatureDoesntExist=Fișierul de semnătură „%1” nu există
VerificationSignatureInvalid=Fișierul de semnătură „%1” nu este valid
VerificationKeyNotFound=Fișierul de semnătură „%1” folosește o cheie necunoscută
VerificationFileNameIncorrect=Numele fișierului este incorect
VerificationFileTagIncorrect=Eticheta fișierului este incorectă
VerificationFileSizeIncorrect=Dimensiunea fișierului este incorectă
VerificationFileHashIncorrect=Hash-ul fișierului este incorect
ExistingFileReadOnly2=Fișierul existent nu a putut fi înlocuit, deoarece este marcat ca doar în citire.
ExistingFileReadOnlyRetry=&Elimină atributul doar în citire și încearcă din nou
ExistingFileReadOnlyKeepExisting=&Păstrează fișierul existent
ErrorReadingExistingDest=A apărut o eroare la încercarea de a citi fișierul existent:
FileExistsSelectAction=Selectează acțiunea
FileExists2=Fișierul există deja.
FileExistsOverwriteExisting=&Suprascrie fișierul existent
FileExistsKeepExisting=&Păstrează fișierul existent
FileExistsOverwriteOrKeepAll=&Fă la fel pentru următoarele conflicte
ExistingFileNewerSelectAction=Selectează acțiunea
ExistingFileNewer2=Fișierul existent este mai nou decât cel pe care încearcă să-l instaleze programul de instalare.
ExistingFileNewerOverwriteExisting=&Suprascrie fișierul existent
ExistingFileNewerKeepExisting=&Păstrează fișierul existent (recomandat)
ExistingFileNewerOverwriteOrKeepAll=&Fă la fel pentru următoarele conflicte
ErrorChangingAttr=A apărut o eroare la încercarea de a modifica atributele fișierului existent:
ErrorCreatingTemp=A apărut o eroare la încercarea de a crea un fișier în folderul de destinație:
ErrorReadingSource=A apărut o eroare la încercarea de a citi fișierul sursă:
ErrorCopying=A apărut o eroare la încercarea de a copia un fișier:
ErrorDownloading=A apărut o eroare la încercarea de a descărca un fișier:
ErrorExtracting=A apărut o eroare la încercarea de a extrage o arhivă:
ErrorReplacingExistingFile=A apărut o eroare la încercarea de a înlocui fișierul existent:
ErrorRestartReplace=RestartReplace nu a reușit:
ErrorRenamingTemp=A apărut o eroare la încercarea de a redenumi un fișier în folderul de destinație:
ErrorRegisterServer=Nu se poate înregistra DLL/OCX: %1
ErrorRegSvr32Failed=RegSvr32 nu a reușit, cu codul de ieșire %1
ErrorRegisterTypeLib=Nu se poate înregistra biblioteca de tipuri: %1

; *** Uninstall display name markings
; used for example as 'My Program (32-bit)'
UninstallDisplayNameMark=%1 (%2)
; used for example as 'My Program (32-bit, All users)'
UninstallDisplayNameMarks=%1 (%2, %3)
UninstallDisplayNameMark32Bit=32 de biți
UninstallDisplayNameMark64Bit=64 de biți
UninstallDisplayNameMarkAllUsers=Toți utilizatorii
UninstallDisplayNameMarkCurrentUser=Utilizatorul curent

; *** Post-installation errors
ErrorOpeningReadme=A apărut o eroare la încercarea de a deschide fișierul README.
ErrorRestartingComputer=Programul de instalare nu a putut reporni computerul. Repornește-l manual.

; *** Uninstaller messages
UninstallNotFound=Fișierul „%1” nu există. Nu se poate dezinstala.
UninstallOpenError=Fișierul „%1” nu a putut fi deschis. Nu se poate dezinstala
UninstallUnsupportedVer=Fișierul jurnal de dezinstalare „%1” are un format pe care această versiune a programului de dezinstalare nu îl recunoaște. Nu se poate dezinstala
UninstallUnknownEntry=În jurnalul de dezinstalare a fost găsită o intrare necunoscută (%1)
ConfirmUninstall=Sigur vrei să elimini complet %1 și toate componentele sale?
UninstallOnlyOnWin64=Această instalare poate fi dezinstalată doar pe Windows pe 64 de biți.
OnlyAdminCanUninstall=Această instalare poate fi dezinstalată doar de un utilizator cu privilegii de administrator.
UninstallStatusLabel=Așteaptă cât timp %1 este eliminat de pe computerul tău.
UninstalledAll=%1 a fost eliminat cu succes de pe computerul tău.
UninstalledMost=Dezinstalarea %1 s-a încheiat.%n%nUnele elemente nu au putut fi eliminate. Le poți elimina manual.
UninstalledAndNeedsRestart=Pentru a finaliza dezinstalarea %1, computerul trebuie repornit.%n%nVrei să repornești acum?
UninstallDataCorrupted=Fișierul „%1” este deteriorat. Nu se poate dezinstala

; *** Uninstallation phase messages
ConfirmDeleteSharedFileTitle=Elimini fișierul partajat?
ConfirmDeleteSharedFile2=Sistemul indică faptul că următorul fișier partajat nu mai este folosit de niciun program. Vrei ca programul de dezinstalare să elimine acest fișier partajat?%n%nDacă unele programe încă folosesc acest fișier și el este eliminat, este posibil ca acele programe să nu mai funcționeze corect. Dacă nu ești sigur, alege Nu. Păstrarea fișierului în sistem nu va cauza probleme.
SharedFileNameLabel=Nume fișier:
SharedFileLocationLabel=Locație:
WizardUninstalling=Starea dezinstalării
StatusUninstalling=Se dezinstalează %1...

; *** Shutdown block reasons
ShutdownBlockReasonInstallingApp=Se instalează %1.
ShutdownBlockReasonUninstallingApp=Se dezinstalează %1.

; The custom messages below aren't used by Setup itself, but if you make
; use of them in your scripts, you'll want to translate them.

[CustomMessages]

NameAndVersion=%1 versiunea %2
AdditionalIcons=Comenzi rapide suplimentare:
CreateDesktopIcon=Creează o comandă rapidă pe &desktop
CreateQuickLaunchIcon=Creează o comandă rapidă în &Lansare rapidă
ProgramOnTheWeb=%1 pe web
UninstallProgram=Dezinstalează %1
LaunchProgram=Lansează %1
AssocFileExtension=&Asociază %1 cu extensia de fișier %2
AssocingFileExtension=Se asociază %1 cu extensia de fișier %2...
AutoStartProgramGroupDescription=Pornire:
AutoStartProgram=Pornește automat %1
AddonHostProgramNotFound=%1 nu a fost găsit în folderul selectat.%n%nVrei să continui oricum?
