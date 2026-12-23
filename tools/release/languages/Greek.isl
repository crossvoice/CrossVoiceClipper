; *** Inno Setup version 6.5.0+ Greek messages, translated from Default.isl for CrossVoice Clipper ***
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
LanguageName=Ελληνικά
LanguageID=$0408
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
SetupAppTitle=Εγκατάσταση
SetupWindowTitle=Εγκατάσταση - %1
UninstallAppTitle=Κατάργηση εγκατάστασης
UninstallAppFullTitle=Κατάργηση εγκατάστασης του %1

; *** Misc. common
InformationTitle=Πληροφορίες
ConfirmTitle=Επιβεβαίωση
ErrorTitle=Σφάλμα

; *** SetupLdr messages
SetupLdrStartupMessage=Θα εγκατασταθεί το %1. Θέλετε να συνεχίσετε;
LdrCannotCreateTemp=Δεν ήταν δυνατή η δημιουργία προσωρινού αρχείου. Η εγκατάσταση ματαιώθηκε
LdrCannotExecTemp=Δεν ήταν δυνατή η εκτέλεση αρχείου στον προσωρινό φάκελο. Η εγκατάσταση ματαιώθηκε
HelpTextNote=

; *** Startup error messages
LastErrorMessage=%1.%n%nΣφάλμα %2: %3
SetupFileMissing=Το αρχείο %1 λείπει από τον φάκελο εγκατάστασης. Διορθώστε το πρόβλημα ή αποκτήστε ένα νέο αντίγραφο του προγράμματος.
SetupFileCorrupt=Τα αρχεία εγκατάστασης είναι κατεστραμμένα. Αποκτήστε ένα νέο αντίγραφο του προγράμματος.
SetupFileCorruptOrWrongVer=Τα αρχεία εγκατάστασης είναι κατεστραμμένα ή δεν είναι συμβατά με αυτήν την έκδοση του προγράμματος εγκατάστασης. Διορθώστε το πρόβλημα ή αποκτήστε ένα νέο αντίγραφο του προγράμματος.
InvalidParameter=Δόθηκε μια μη έγκυρη παράμετρος στη γραμμή εντολών:%n%n%1
SetupAlreadyRunning=Το πρόγραμμα εγκατάστασης εκτελείται ήδη.
WindowsVersionNotSupported=Αυτό το πρόγραμμα δεν υποστηρίζει την έκδοση των Windows που εκτελείται στον υπολογιστή σας.
WindowsServicePackRequired=Αυτό το πρόγραμμα απαιτεί %1 Service Pack %2 ή νεότερο.
NotOnThisPlatform=Αυτό το πρόγραμμα δεν εκτελείται σε %1.
OnlyOnThisPlatform=Αυτό το πρόγραμμα πρέπει να εκτελεστεί σε %1.
OnlyOnTheseArchitectures=Αυτό το πρόγραμμα μπορεί να εγκατασταθεί μόνο σε εκδόσεις των Windows σχεδιασμένες για τις παρακάτω αρχιτεκτονικές επεξεργαστή:%n%n%1
WinVersionTooLowError=Αυτό το πρόγραμμα απαιτεί %1 έκδοση %2 ή νεότερη.
WinVersionTooHighError=Αυτό το πρόγραμμα δεν μπορεί να εγκατασταθεί σε %1 έκδοση %2 ή νεότερη.
AdminPrivilegesRequired=Για να εγκαταστήσετε αυτό το πρόγραμμα, πρέπει να έχετε συνδεθεί ως διαχειριστής.
PowerUserPrivilegesRequired=Για να εγκαταστήσετε αυτό το πρόγραμμα, πρέπει να έχετε συνδεθεί ως διαχειριστής ή ως μέλος της ομάδας Power Users.
SetupAppRunningError=Το πρόγραμμα εγκατάστασης εντόπισε ότι το %1 εκτελείται αυτήν τη στιγμή.%n%nΚλείστε τώρα όλες τις παρουσίες του και, στη συνέχεια, κάντε κλικ στο «OK» για να συνεχίσετε ή στο «Άκυρο» για έξοδο.
UninstallAppRunningError=Το πρόγραμμα κατάργησης εγκατάστασης εντόπισε ότι το %1 εκτελείται αυτήν τη στιγμή.%n%nΚλείστε τώρα όλες τις παρουσίες του και, στη συνέχεια, κάντε κλικ στο «OK» για να συνεχίσετε ή στο «Άκυρο» για έξοδο.

; *** Startup questions
PrivilegesRequiredOverrideTitle=Επιλογή λειτουργίας εγκατάστασης
PrivilegesRequiredOverrideInstruction=Επιλέξτε λειτουργία εγκατάστασης
PrivilegesRequiredOverrideText1=Το %1 μπορεί να εγκατασταθεί για όλους τους χρήστες (απαιτούνται δικαιώματα διαχειριστή) ή μόνο για εσάς.
PrivilegesRequiredOverrideText2=Το %1 μπορεί να εγκατασταθεί μόνο για εσάς ή για όλους τους χρήστες (απαιτούνται δικαιώματα διαχειριστή).
PrivilegesRequiredOverrideAllUsers=Εγκατάσταση για ό&λους τους χρήστες
PrivilegesRequiredOverrideAllUsersRecommended=Εγκατάσταση για ό&λους τους χρήστες (συνιστάται)
PrivilegesRequiredOverrideCurrentUser=Εγκατάσταση μόνο για &εμένα
PrivilegesRequiredOverrideCurrentUserRecommended=Εγκατάσταση μόνο για &εμένα (συνιστάται)

; *** Misc. errors
ErrorCreatingDir=Το πρόγραμμα εγκατάστασης δεν μπόρεσε να δημιουργήσει τον φάκελο «%1»
ErrorTooManyFilesInDir=Δεν ήταν δυνατή η δημιουργία αρχείου στον φάκελο «%1», επειδή περιέχει πάρα πολλά αρχεία

; *** Setup common messages
ExitSetupTitle=Έξοδος από την εγκατάσταση
ExitSetupMessage=Η εγκατάσταση δεν ολοκληρώθηκε. Αν πραγματοποιήσετε έξοδο τώρα, το πρόγραμμα δεν θα εγκατασταθεί.%n%nΜπορείτε να εκτελέσετε ξανά το πρόγραμμα εγκατάστασης αργότερα για να ολοκληρώσετε την εγκατάσταση.%n%nΈξοδος από την εγκατάσταση;
AboutSetupMenuItem=&Πληροφορίες για το πρόγραμμα εγκατάστασης...
AboutSetupTitle=Πληροφορίες για το πρόγραμμα εγκατάστασης
AboutSetupMessage=%1 έκδοση %2%n%3%n%nΑρχική σελίδα του %1:%n%4
AboutSetupNote=
TranslatorNote=

; *** Buttons
ButtonBack=< &Πίσω
ButtonNext=&Επόμενο >
ButtonInstall=&Εγκατάσταση
ButtonOK=OK
ButtonCancel=Άκυρο
ButtonYes=&Ναι
ButtonYesToAll=Ναι σε ό&λα
ButtonNo=Ό&χι
ButtonNoToAll=Όχι σε όλ&α
ButtonFinish=&Τέλος
ButtonBrowse=&Αναζήτηση...
ButtonWizardBrowse=Ανα&ζήτηση...
ButtonNewFolder=&Δημιουργία νέου φακέλου

; *** "Select Language" dialog messages
SelectLanguageTitle=Επιλογή γλώσσας εγκατάστασης
SelectLanguageLabel=Επιλέξτε τη γλώσσα που θα χρησιμοποιηθεί κατά την εγκατάσταση.

; *** Common wizard text
ClickNext=Κάντε κλικ στο «Επόμενο» για να συνεχίσετε ή στο «Άκυρο» για έξοδο από την εγκατάσταση.
BeveledLabel=
BrowseDialogTitle=Αναζήτηση φακέλου
BrowseDialogLabel=Επιλέξτε έναν φάκελο από την παρακάτω λίστα και, στη συνέχεια, κάντε κλικ στο «OK».
NewFolderName=Νέος φάκελος

; *** "Welcome" wizard page
WelcomeLabel1=Καλώς ορίσατε στον Οδηγό εγκατάστασης του [name]
WelcomeLabel2=Θα εγκατασταθεί το [name/ver] στον υπολογιστή σας.%n%nΣυνιστάται να κλείσετε όλες τις άλλες εφαρμογές πριν συνεχίσετε.

; *** "Password" wizard page
WizardPassword=Κωδικός πρόσβασης
PasswordLabel1=Αυτή η εγκατάσταση προστατεύεται με κωδικό πρόσβασης.
PasswordLabel3=Πληκτρολογήστε τον κωδικό πρόσβασης και, στη συνέχεια, κάντε κλικ στο «Επόμενο» για να συνεχίσετε. Οι κωδικοί πρόσβασης κάνουν διάκριση πεζών-κεφαλαίων.
PasswordEditLabel=&Κωδικός πρόσβασης:
IncorrectPassword=Ο κωδικός πρόσβασης που πληκτρολογήσατε δεν είναι σωστός. Δοκιμάστε ξανά.

; *** "License Agreement" wizard page
WizardLicense=Συμφωνία άδειας χρήσης
LicenseLabel=Διαβάστε τις παρακάτω σημαντικές πληροφορίες πριν συνεχίσετε.
LicenseLabel3=Διαβάστε την παρακάτω Συμφωνία άδειας χρήσης. Πρέπει να αποδεχτείτε τους όρους αυτής της συμφωνίας πριν συνεχίσετε την εγκατάσταση.
LicenseAccepted=&Αποδέχομαι τη συμφωνία
LicenseNotAccepted=&Δεν αποδέχομαι τη συμφωνία

; *** "Information" wizard pages
WizardInfoBefore=Πληροφορίες
InfoBeforeLabel=Διαβάστε τις παρακάτω σημαντικές πληροφορίες πριν συνεχίσετε.
InfoBeforeClickLabel=Όταν είστε έτοιμοι να συνεχίσετε την εγκατάσταση, κάντε κλικ στο «Επόμενο».
WizardInfoAfter=Πληροφορίες
InfoAfterLabel=Διαβάστε τις παρακάτω σημαντικές πληροφορίες πριν συνεχίσετε.
InfoAfterClickLabel=Όταν είστε έτοιμοι να συνεχίσετε την εγκατάσταση, κάντε κλικ στο «Επόμενο».

; *** "User Information" wizard page
WizardUserInfo=Πληροφορίες χρήστη
UserInfoDesc=Πληκτρολογήστε τα στοιχεία σας.
UserInfoName=Όνομα &χρήστη:
UserInfoOrg=&Οργανισμός:
UserInfoSerial=&Σειριακός αριθμός:
UserInfoNameRequired=Πρέπει να πληκτρολογήσετε ένα όνομα.

; *** "Select Destination Location" wizard page
WizardSelectDir=Επιλογή θέσης προορισμού
SelectDirDesc=Πού θα εγκατασταθεί το [name];
SelectDirLabel3=Το πρόγραμμα εγκατάστασης θα εγκαταστήσει το [name] στον παρακάτω φάκελο.
SelectDirBrowseLabel=Για να συνεχίσετε, κάντε κλικ στο «Επόμενο». Αν θέλετε να επιλέξετε διαφορετικό φάκελο, κάντε κλικ στο «Αναζήτηση».
DiskSpaceGBLabel=Απαιτούνται τουλάχιστον [gb] GB ελεύθερου χώρου στον δίσκο.
DiskSpaceMBLabel=Απαιτούνται τουλάχιστον [mb] MB ελεύθερου χώρου στον δίσκο.
CannotInstallToNetworkDrive=Το πρόγραμμα εγκατάστασης δεν μπορεί να κάνει εγκατάσταση σε μονάδα δικτύου.
CannotInstallToUNCPath=Το πρόγραμμα εγκατάστασης δεν μπορεί να κάνει εγκατάσταση σε διαδρομή UNC.
InvalidPath=Πρέπει να πληκτρολογήσετε μια πλήρη διαδρομή με γράμμα μονάδας δίσκου, για παράδειγμα:%n%nC:\APP%n%nή μια διαδρομή UNC της μορφής:%n%n\\server\share
InvalidDrive=Η μονάδα δίσκου ή το κοινόχρηστο στοιχείο UNC που επιλέξατε δεν υπάρχει ή δεν είναι προσβάσιμο. Επιλέξτε κάποιο άλλο.
DiskSpaceWarningTitle=Ανεπαρκής χώρος στον δίσκο
DiskSpaceWarning=Για την εγκατάσταση απαιτούνται τουλάχιστον %1 KB ελεύθερου χώρου, αλλά η επιλεγμένη μονάδα δίσκου διαθέτει μόνο %2 KB.%n%nΘέλετε να συνεχίσετε παρ' όλα αυτά;
DirNameTooLong=Το όνομα ή η διαδρομή του φακέλου είναι πολύ μεγάλα.
InvalidDirName=Το όνομα του φακέλου δεν είναι έγκυρο.
BadDirName32=Τα ονόματα φακέλων δεν μπορούν να περιέχουν κανέναν από τους παρακάτω χαρακτήρες:%n%n%1
DirExistsTitle=Ο φάκελος υπάρχει
DirExists=Ο φάκελος:%n%n%1%n%nυπάρχει ήδη. Θέλετε να γίνει εγκατάσταση σε αυτόν τον φάκελο παρ' όλα αυτά;
DirDoesntExistTitle=Ο φάκελος δεν υπάρχει
DirDoesntExist=Ο φάκελος:%n%n%1%n%nδεν υπάρχει. Θέλετε να δημιουργηθεί ο φάκελος;

; *** "Select Components" wizard page
WizardSelectComponents=Επιλογή στοιχείων
SelectComponentsDesc=Ποια στοιχεία θα εγκατασταθούν;
SelectComponentsLabel2=Επιλέξτε τα στοιχεία που θέλετε να εγκαταστήσετε και καταργήστε την επιλογή των στοιχείων που δεν θέλετε να εγκαταστήσετε. Κάντε κλικ στο «Επόμενο» όταν είστε έτοιμοι να συνεχίσετε.
FullInstallation=Πλήρης εγκατάσταση
; if possible don't translate 'Compact' as 'Minimal' (I mean 'Minimal' in your language)
CompactInstallation=Συμπαγής εγκατάσταση
CustomInstallation=Προσαρμοσμένη εγκατάσταση
NoUninstallWarningTitle=Τα στοιχεία υπάρχουν
NoUninstallWarning=Το πρόγραμμα εγκατάστασης εντόπισε ότι τα παρακάτω στοιχεία είναι ήδη εγκατεστημένα στον υπολογιστή σας:%n%n%1%n%nΑν καταργήσετε την επιλογή αυτών των στοιχείων, η εγκατάστασή τους δεν θα καταργηθεί.%n%nΘέλετε να συνεχίσετε παρ' όλα αυτά;
ComponentSize1=%1 KB
ComponentSize2=%1 MB
ComponentsDiskSpaceGBLabel=Η τρέχουσα επιλογή απαιτεί τουλάχιστον [gb] GB χώρου στον δίσκο.
ComponentsDiskSpaceMBLabel=Η τρέχουσα επιλογή απαιτεί τουλάχιστον [mb] MB χώρου στον δίσκο.

; *** "Select Additional Tasks" wizard page
WizardSelectTasks=Επιλογή πρόσθετων εργασιών
SelectTasksDesc=Ποιες πρόσθετες εργασίες θα εκτελεστούν;
SelectTasksLabel2=Επιλέξτε τις πρόσθετες εργασίες που θέλετε να εκτελέσει το πρόγραμμα εγκατάστασης κατά την εγκατάσταση του [name] και, στη συνέχεια, κάντε κλικ στο «Επόμενο».

; *** "Select Start Menu Folder" wizard page
WizardSelectProgramGroup=Επιλογή φακέλου στο μενού «Έναρξη»
SelectStartMenuFolderDesc=Πού θα τοποθετήσει το πρόγραμμα εγκατάστασης τις συντομεύσεις του προγράμματος;
SelectStartMenuFolderLabel3=Το πρόγραμμα εγκατάστασης θα δημιουργήσει τις συντομεύσεις του προγράμματος στον παρακάτω φάκελο του μενού «Έναρξη».
SelectStartMenuFolderBrowseLabel=Για να συνεχίσετε, κάντε κλικ στο «Επόμενο». Αν θέλετε να επιλέξετε διαφορετικό φάκελο, κάντε κλικ στο «Αναζήτηση».
MustEnterGroupName=Πρέπει να πληκτρολογήσετε ένα όνομα φακέλου.
GroupNameTooLong=Το όνομα ή η διαδρομή του φακέλου είναι πολύ μεγάλα.
InvalidGroupName=Το όνομα του φακέλου δεν είναι έγκυρο.
BadGroupName=Το όνομα του φακέλου δεν μπορεί να περιέχει κανέναν από τους παρακάτω χαρακτήρες:%n%n%1
NoProgramGroupCheck2=&Να μη δημιουργηθεί φάκελος στο μενού «Έναρξη»

; *** "Ready to Install" wizard page
WizardReady=Έτοιμο για εγκατάσταση
ReadyLabel1=Το πρόγραμμα εγκατάστασης είναι έτοιμο να ξεκινήσει την εγκατάσταση του [name] στον υπολογιστή σας.
ReadyLabel2a=Κάντε κλικ στο «Εγκατάσταση» για να συνεχίσετε την εγκατάσταση ή στο «Πίσω» αν θέλετε να ελέγξετε ή να αλλάξετε κάποια ρύθμιση.
ReadyLabel2b=Κάντε κλικ στο «Εγκατάσταση» για να συνεχίσετε την εγκατάσταση.
ReadyMemoUserInfo=Πληροφορίες χρήστη:
ReadyMemoDir=Θέση προορισμού:
ReadyMemoType=Τύπος εγκατάστασης:
ReadyMemoComponents=Επιλεγμένα στοιχεία:
ReadyMemoGroup=Φάκελος στο μενού «Έναρξη»:
ReadyMemoTasks=Πρόσθετες εργασίες:

; *** TDownloadWizardPage wizard page and DownloadTemporaryFile
DownloadingLabel2=Λήψη αρχείων...
ButtonStopDownload=&Διακοπή λήψης
StopDownload=Είστε βέβαιοι ότι θέλετε να διακόψετε τη λήψη;
ErrorDownloadAborted=Η λήψη ματαιώθηκε
ErrorDownloadFailed=Η λήψη απέτυχε: %1 %2
ErrorDownloadSizeFailed=Η λήψη του μεγέθους απέτυχε: %1 %2
ErrorProgress=Μη έγκυρη πρόοδος: %1 από %2
ErrorFileSize=Μη έγκυρο μέγεθος αρχείου: αναμενόταν %1, βρέθηκε %2

; *** TExtractionWizardPage wizard page and ExtractArchive
ExtractingLabel=Εξαγωγή αρχείων...
ButtonStopExtraction=&Διακοπή εξαγωγής
StopExtraction=Είστε βέβαιοι ότι θέλετε να διακόψετε την εξαγωγή;
ErrorExtractionAborted=Η εξαγωγή ματαιώθηκε
ErrorExtractionFailed=Η εξαγωγή απέτυχε: %1

; *** Archive extraction failure details
ArchiveIncorrectPassword=Ο κωδικός πρόσβασης είναι λανθασμένος
ArchiveIsCorrupted=Το αρχείο συμπίεσης είναι κατεστραμμένο
ArchiveUnsupportedFormat=Η μορφή του αρχείου συμπίεσης δεν υποστηρίζεται

; *** "Preparing to Install" wizard page
WizardPreparing=Προετοιμασία εγκατάστασης
PreparingDesc=Το πρόγραμμα εγκατάστασης προετοιμάζει την εγκατάσταση του [name] στον υπολογιστή σας.
PreviousInstallNotCompleted=Η εγκατάσταση/κατάργηση ενός προηγούμενου προγράμματος δεν ολοκληρώθηκε. Θα πρέπει να επανεκκινήσετε τον υπολογιστή σας για να ολοκληρωθεί εκείνη η εγκατάσταση.%n%nΜετά την επανεκκίνηση του υπολογιστή σας, εκτελέστε ξανά το πρόγραμμα εγκατάστασης για να ολοκληρώσετε την εγκατάσταση του [name].
CannotContinue=Το πρόγραμμα εγκατάστασης δεν μπορεί να συνεχίσει. Κάντε κλικ στο «Άκυρο» για έξοδο.
ApplicationsFound=Οι παρακάτω εφαρμογές χρησιμοποιούν αρχεία που πρέπει να ενημερωθούν από το πρόγραμμα εγκατάστασης. Συνιστάται να επιτρέψετε στο πρόγραμμα εγκατάστασης να κλείσει αυτόματα αυτές τις εφαρμογές.
ApplicationsFound2=Οι παρακάτω εφαρμογές χρησιμοποιούν αρχεία που πρέπει να ενημερωθούν από το πρόγραμμα εγκατάστασης. Συνιστάται να επιτρέψετε στο πρόγραμμα εγκατάστασης να κλείσει αυτόματα αυτές τις εφαρμογές. Μετά την ολοκλήρωση της εγκατάστασης, το πρόγραμμα εγκατάστασης θα επιχειρήσει να επανεκκινήσει τις εφαρμογές.
CloseApplications=&Αυτόματο κλείσιμο των εφαρμογών
DontCloseApplications=&Να μην κλείσουν οι εφαρμογές
ErrorCloseApplications=Το πρόγραμμα εγκατάστασης δεν μπόρεσε να κλείσει αυτόματα όλες τις εφαρμογές. Συνιστάται να κλείσετε όλες τις εφαρμογές που χρησιμοποιούν αρχεία τα οποία πρέπει να ενημερωθούν από το πρόγραμμα εγκατάστασης πριν συνεχίσετε.
PrepareToInstallNeedsRestart=Το πρόγραμμα εγκατάστασης πρέπει να επανεκκινήσει τον υπολογιστή σας. Μετά την επανεκκίνηση του υπολογιστή σας, εκτελέστε ξανά το πρόγραμμα εγκατάστασης για να ολοκληρώσετε την εγκατάσταση του [name].%n%nΘέλετε να γίνει επανεκκίνηση τώρα;

; *** "Installing" wizard page
WizardInstalling=Εγκατάσταση
InstallingLabel=Περιμένετε όσο το πρόγραμμα εγκατάστασης εγκαθιστά το [name] στον υπολογιστή σας.

; *** "Setup Completed" wizard page
FinishedHeadingLabel=Ολοκλήρωση του Οδηγού εγκατάστασης του [name]
FinishedLabelNoIcons=Το πρόγραμμα εγκατάστασης ολοκλήρωσε την εγκατάσταση του [name] στον υπολογιστή σας.
FinishedLabel=Το πρόγραμμα εγκατάστασης ολοκλήρωσε την εγκατάσταση του [name] στον υπολογιστή σας. Μπορείτε να εκκινήσετε την εφαρμογή επιλέγοντας τις συντομεύσεις που εγκαταστάθηκαν.
ClickFinish=Κάντε κλικ στο «Τέλος» για έξοδο από την εγκατάσταση.
FinishedRestartLabel=Για να ολοκληρωθεί η εγκατάσταση του [name], το πρόγραμμα εγκατάστασης πρέπει να επανεκκινήσει τον υπολογιστή σας. Θέλετε να γίνει επανεκκίνηση τώρα;
FinishedRestartMessage=Για να ολοκληρωθεί η εγκατάσταση του [name], το πρόγραμμα εγκατάστασης πρέπει να επανεκκινήσει τον υπολογιστή σας.%n%nΘέλετε να γίνει επανεκκίνηση τώρα;
ShowReadmeCheck=Ναι, θέλω να δω το αρχείο README
YesRadio=&Ναι, να γίνει επανεκκίνηση του υπολογιστή τώρα
NoRadio=Ό&χι, θα επανεκκινήσω τον υπολογιστή αργότερα
; used for example as 'Run MyProg.exe'
RunEntryExec=Εκτέλεση του %1
; used for example as 'View Readme.txt'
RunEntryShellExec=Προβολή του %1

; *** "Setup Needs the Next Disk" stuff
ChangeDiskTitle=Το πρόγραμμα εγκατάστασης χρειάζεται τον επόμενο δίσκο
SelectDiskLabel2=Τοποθετήστε τον δίσκο %1 και κάντε κλικ στο «OK».%n%nΑν τα αρχεία αυτού του δίσκου βρίσκονται σε φάκελο διαφορετικό από αυτόν που εμφανίζεται παρακάτω, πληκτρολογήστε τη σωστή διαδρομή ή κάντε κλικ στο «Αναζήτηση».
PathLabel=&Διαδρομή:
FileNotInDir2=Δεν ήταν δυνατός ο εντοπισμός του αρχείου «%1» στο «%2». Τοποθετήστε τον σωστό δίσκο ή επιλέξτε άλλο φάκελο.
SelectDirectoryLabel=Καθορίστε τη θέση του επόμενου δίσκου.

; *** Installation phase messages
SetupAborted=Η εγκατάσταση δεν ολοκληρώθηκε.%n%nΔιορθώστε το πρόβλημα και εκτελέστε ξανά το πρόγραμμα εγκατάστασης.
AbortRetryIgnoreSelectAction=Επιλέξτε ενέργεια
AbortRetryIgnoreRetry=&Επανάληψη
AbortRetryIgnoreIgnore=&Παράβλεψη του σφάλματος και συνέχεια
AbortRetryIgnoreCancel=Ακύρωση της εγκατάστασης
RetryCancelSelectAction=Επιλέξτε ενέργεια
RetryCancelRetry=&Επανάληψη
RetryCancelCancel=Άκυρο

; *** Installation status messages
StatusClosingApplications=Κλείσιμο εφαρμογών...
StatusCreateDirs=Δημιουργία φακέλων...
StatusExtractFiles=Εξαγωγή αρχείων...
StatusDownloadFiles=Λήψη αρχείων...
StatusCreateIcons=Δημιουργία συντομεύσεων...
StatusCreateIniEntries=Δημιουργία καταχωρήσεων INI...
StatusCreateRegistryEntries=Δημιουργία καταχωρήσεων μητρώου...
StatusRegisterFiles=Καταχώρηση αρχείων...
StatusSavingUninstall=Αποθήκευση πληροφοριών κατάργησης εγκατάστασης...
StatusRunProgram=Ολοκλήρωση της εγκατάστασης...
StatusRestartingApplications=Επανεκκίνηση εφαρμογών...
StatusRollback=Αναίρεση αλλαγών...

; *** Misc. errors
ErrorInternal2=Εσωτερικό σφάλμα: %1
ErrorFunctionFailedNoCode=Η κλήση %1 απέτυχε
ErrorFunctionFailed=Η κλήση %1 απέτυχε· κωδικός %2
ErrorFunctionFailedWithMessage=Η κλήση %1 απέτυχε· κωδικός %2.%n%3
ErrorExecutingProgram=Δεν ήταν δυνατή η εκτέλεση του αρχείου:%n%1

; *** Registry errors
ErrorRegOpenKey=Σφάλμα κατά το άνοιγμα του κλειδιού μητρώου:%n%1\%2
ErrorRegCreateKey=Σφάλμα κατά τη δημιουργία του κλειδιού μητρώου:%n%1\%2
ErrorRegWriteKey=Σφάλμα κατά την εγγραφή στο κλειδί μητρώου:%n%1\%2

; *** INI errors
ErrorIniEntry=Σφάλμα κατά τη δημιουργία καταχώρησης INI στο αρχείο «%1».

; *** File copying errors
FileAbortRetryIgnoreSkipNotRecommended=Παρά&λειψη αυτού του αρχείου (δεν συνιστάται)
FileAbortRetryIgnoreIgnoreNotRecommended=&Παράβλεψη του σφάλματος και συνέχεια (δεν συνιστάται)
SourceIsCorrupted=Το αρχείο προέλευσης είναι κατεστραμμένο
SourceDoesntExist=Το αρχείο προέλευσης «%1» δεν υπάρχει
SourceVerificationFailed=Η επαλήθευση του αρχείου προέλευσης απέτυχε: %1
VerificationSignatureDoesntExist=Το αρχείο υπογραφής «%1» δεν υπάρχει
VerificationSignatureInvalid=Το αρχείο υπογραφής «%1» δεν είναι έγκυρο
VerificationKeyNotFound=Το αρχείο υπογραφής «%1» χρησιμοποιεί άγνωστο κλειδί
VerificationFileNameIncorrect=Το όνομα του αρχείου είναι λανθασμένο
VerificationFileTagIncorrect=Η ετικέτα του αρχείου είναι λανθασμένη
VerificationFileSizeIncorrect=Το μέγεθος του αρχείου είναι λανθασμένο
VerificationFileHashIncorrect=Η τιμή κατακερματισμού του αρχείου είναι λανθασμένη
ExistingFileReadOnly2=Δεν ήταν δυνατή η αντικατάσταση του υπάρχοντος αρχείου, επειδή έχει επισημανθεί ως μόνο για ανάγνωση.
ExistingFileReadOnlyRetry=&Κατάργηση του χαρακτηριστικού «Μόνο για ανάγνωση» και επανάληψη
ExistingFileReadOnlyKeepExisting=&Διατήρηση του υπάρχοντος αρχείου
ErrorReadingExistingDest=Παρουσιάστηκε σφάλμα κατά την ανάγνωση του υπάρχοντος αρχείου:
FileExistsSelectAction=Επιλέξτε ενέργεια
FileExists2=Το αρχείο υπάρχει ήδη.
FileExistsOverwriteExisting=&Αντικατάσταση του υπάρχοντος αρχείου
FileExistsKeepExisting=&Διατήρηση του υπάρχοντος αρχείου
FileExistsOverwriteOrKeepAll=&Να γίνει το ίδιο και για τις επόμενες διενέξεις
ExistingFileNewerSelectAction=Επιλέξτε ενέργεια
ExistingFileNewer2=Το υπάρχον αρχείο είναι νεότερο από αυτό που προσπαθεί να εγκαταστήσει το πρόγραμμα εγκατάστασης.
ExistingFileNewerOverwriteExisting=&Αντικατάσταση του υπάρχοντος αρχείου
ExistingFileNewerKeepExisting=&Διατήρηση του υπάρχοντος αρχείου (συνιστάται)
ExistingFileNewerOverwriteOrKeepAll=&Να γίνει το ίδιο και για τις επόμενες διενέξεις
ErrorChangingAttr=Παρουσιάστηκε σφάλμα κατά την αλλαγή των χαρακτηριστικών του υπάρχοντος αρχείου:
ErrorCreatingTemp=Παρουσιάστηκε σφάλμα κατά τη δημιουργία αρχείου στον φάκελο προορισμού:
ErrorReadingSource=Παρουσιάστηκε σφάλμα κατά την ανάγνωση του αρχείου προέλευσης:
ErrorCopying=Παρουσιάστηκε σφάλμα κατά την αντιγραφή ενός αρχείου:
ErrorDownloading=Παρουσιάστηκε σφάλμα κατά τη λήψη ενός αρχείου:
ErrorExtracting=Παρουσιάστηκε σφάλμα κατά την εξαγωγή ενός αρχείου συμπίεσης:
ErrorReplacingExistingFile=Παρουσιάστηκε σφάλμα κατά την αντικατάσταση του υπάρχοντος αρχείου:
ErrorRestartReplace=Το RestartReplace απέτυχε:
ErrorRenamingTemp=Παρουσιάστηκε σφάλμα κατά τη μετονομασία ενός αρχείου στον φάκελο προορισμού:
ErrorRegisterServer=Δεν ήταν δυνατή η καταχώρηση του DLL/OCX: %1
ErrorRegSvr32Failed=Το RegSvr32 απέτυχε με κωδικό εξόδου %1
ErrorRegisterTypeLib=Δεν ήταν δυνατή η καταχώρηση της βιβλιοθήκης τύπων: %1

; *** Uninstall display name markings
; used for example as 'My Program (32-bit)'
UninstallDisplayNameMark=%1 (%2)
; used for example as 'My Program (32-bit, All users)'
UninstallDisplayNameMarks=%1 (%2, %3)
UninstallDisplayNameMark32Bit=32 bit
UninstallDisplayNameMark64Bit=64 bit
UninstallDisplayNameMarkAllUsers=Όλοι οι χρήστες
UninstallDisplayNameMarkCurrentUser=Τρέχων χρήστης

; *** Post-installation errors
ErrorOpeningReadme=Παρουσιάστηκε σφάλμα κατά το άνοιγμα του αρχείου README.
ErrorRestartingComputer=Το πρόγραμμα εγκατάστασης δεν μπόρεσε να επανεκκινήσει τον υπολογιστή. Κάντε την επανεκκίνηση χειροκίνητα.

; *** Uninstaller messages
UninstallNotFound=Το αρχείο «%1» δεν υπάρχει. Δεν είναι δυνατή η κατάργηση της εγκατάστασης.
UninstallOpenError=Δεν ήταν δυνατό το άνοιγμα του αρχείου «%1». Δεν είναι δυνατή η κατάργηση της εγκατάστασης
UninstallUnsupportedVer=Το αρχείο καταγραφής κατάργησης εγκατάστασης «%1» έχει μορφή που δεν αναγνωρίζεται από αυτήν την έκδοση του προγράμματος κατάργησης εγκατάστασης. Δεν είναι δυνατή η κατάργηση της εγκατάστασης
UninstallUnknownEntry=Εντοπίστηκε άγνωστη καταχώρηση (%1) στο αρχείο καταγραφής κατάργησης εγκατάστασης
ConfirmUninstall=Είστε βέβαιοι ότι θέλετε να καταργήσετε πλήρως το %1 και όλα τα στοιχεία του;
UninstallOnlyOnWin64=Η κατάργηση αυτής της εγκατάστασης είναι δυνατή μόνο σε Windows 64 bit.
OnlyAdminCanUninstall=Η κατάργηση αυτής της εγκατάστασης είναι δυνατή μόνο από χρήστη με δικαιώματα διαχειριστή.
UninstallStatusLabel=Περιμένετε όσο καταργείται το %1 από τον υπολογιστή σας.
UninstalledAll=Το %1 καταργήθηκε με επιτυχία από τον υπολογιστή σας.
UninstalledMost=Η κατάργηση της εγκατάστασης του %1 ολοκληρώθηκε.%n%nΟρισμένα στοιχεία δεν ήταν δυνατό να καταργηθούν. Μπορείτε να τα καταργήσετε χειροκίνητα.
UninstalledAndNeedsRestart=Για να ολοκληρωθεί η κατάργηση της εγκατάστασης του %1, πρέπει να γίνει επανεκκίνηση του υπολογιστή σας.%n%nΘέλετε να γίνει επανεκκίνηση τώρα;
UninstallDataCorrupted=Το αρχείο «%1» είναι κατεστραμμένο. Δεν είναι δυνατή η κατάργηση της εγκατάστασης

; *** Uninstallation phase messages
ConfirmDeleteSharedFileTitle=Κατάργηση κοινόχρηστου αρχείου;
ConfirmDeleteSharedFile2=Το σύστημα υποδεικνύει ότι το παρακάτω κοινόχρηστο αρχείο δεν χρησιμοποιείται πλέον από κανένα πρόγραμμα. Θέλετε το πρόγραμμα κατάργησης εγκατάστασης να καταργήσει αυτό το κοινόχρηστο αρχείο;%n%nΑν κάποια προγράμματα εξακολουθούν να χρησιμοποιούν αυτό το αρχείο και το αρχείο καταργηθεί, τα προγράμματα αυτά ενδέχεται να μη λειτουργούν σωστά. Αν δεν είστε βέβαιοι, επιλέξτε «Όχι». Αν αφήσετε το αρχείο στο σύστημά σας, δεν θα προκληθεί καμία βλάβη.
SharedFileNameLabel=Όνομα αρχείου:
SharedFileLocationLabel=Θέση:
WizardUninstalling=Κατάσταση κατάργησης εγκατάστασης
StatusUninstalling=Κατάργηση εγκατάστασης του %1...

; *** Shutdown block reasons
ShutdownBlockReasonInstallingApp=Εγκατάσταση του %1.
ShutdownBlockReasonUninstallingApp=Κατάργηση εγκατάστασης του %1.

; The custom messages below aren't used by Setup itself, but if you make
; use of them in your scripts, you'll want to translate them.

[CustomMessages]

NameAndVersion=%1 έκδοση %2
AdditionalIcons=Πρόσθετες συντομεύσεις:
CreateDesktopIcon=Δημιουργία συντόμευσης στην &επιφάνεια εργασίας
CreateQuickLaunchIcon=Δημιουργία συντόμευσης στη &Γρήγορη εκκίνηση
ProgramOnTheWeb=Το %1 στο Web
UninstallProgram=Κατάργηση εγκατάστασης του %1
LaunchProgram=Εκκίνηση του %1
AssocFileExtension=&Συσχέτιση του %1 με την επέκταση αρχείου %2
AssocingFileExtension=Συσχέτιση του %1 με την επέκταση αρχείου %2...
AutoStartProgramGroupDescription=Εκκίνηση:
AutoStartProgram=Αυτόματη εκκίνηση του %1
AddonHostProgramNotFound=Δεν ήταν δυνατός ο εντοπισμός του %1 στον φάκελο που επιλέξατε.%n%nΘέλετε να συνεχίσετε παρ' όλα αυτά;
