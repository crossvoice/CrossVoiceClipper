; *** Inno Setup version 6.5.0+ Indonesian messages, translated from Default.isl for CrossVoice Clipper ***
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
LanguageName=Bahasa Indonesia
LanguageID=$0421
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
SetupAppTitle=Penyiapan
SetupWindowTitle=Penyiapan - %1
UninstallAppTitle=Hapus Instalan
UninstallAppFullTitle=Hapus Instalan %1

; *** Misc. common
InformationTitle=Informasi
ConfirmTitle=Konfirmasi
ErrorTitle=Kesalahan

; *** SetupLdr messages
SetupLdrStartupMessage=Ini akan menginstal %1. Apakah Anda ingin melanjutkan?
LdrCannotCreateTemp=Tidak dapat membuat file sementara. Penyiapan dibatalkan
LdrCannotExecTemp=Tidak dapat menjalankan file di direktori sementara. Penyiapan dibatalkan
HelpTextNote=

; *** Startup error messages
LastErrorMessage=%1.%n%nKesalahan %2: %3
SetupFileMissing=File %1 tidak ditemukan di direktori instalasi. Harap perbaiki masalah tersebut atau dapatkan salinan baru program ini.
SetupFileCorrupt=File penyiapan rusak. Harap dapatkan salinan baru program ini.
SetupFileCorruptOrWrongVer=File penyiapan rusak atau tidak kompatibel dengan versi Penyiapan ini. Harap perbaiki masalah tersebut atau dapatkan salinan baru program ini.
InvalidParameter=Parameter yang tidak valid diberikan pada baris perintah:%n%n%1
SetupAlreadyRunning=Penyiapan sudah berjalan.
WindowsVersionNotSupported=Program ini tidak mendukung versi Windows yang berjalan di komputer Anda.
WindowsServicePackRequired=Program ini memerlukan %1 Service Pack %2 atau yang lebih baru.
NotOnThisPlatform=Program ini tidak akan berjalan di %1.
OnlyOnThisPlatform=Program ini harus dijalankan di %1.
OnlyOnTheseArchitectures=Program ini hanya dapat diinstal pada versi Windows yang dirancang untuk arsitektur prosesor berikut:%n%n%1
WinVersionTooLowError=Program ini memerlukan %1 versi %2 atau yang lebih baru.
WinVersionTooHighError=Program ini tidak dapat diinstal pada %1 versi %2 atau yang lebih baru.
AdminPrivilegesRequired=Anda harus masuk sebagai administrator saat menginstal program ini.
PowerUserPrivilegesRequired=Anda harus masuk sebagai administrator atau sebagai anggota grup Power Users saat menginstal program ini.
SetupAppRunningError=Penyiapan mendeteksi bahwa %1 sedang berjalan.%n%nHarap tutup semua instansnya sekarang, lalu klik OK untuk melanjutkan, atau Batal untuk keluar.
UninstallAppRunningError=Penghapus instalan mendeteksi bahwa %1 sedang berjalan.%n%nHarap tutup semua instansnya sekarang, lalu klik OK untuk melanjutkan, atau Batal untuk keluar.

; *** Startup questions
PrivilegesRequiredOverrideTitle=Pilih Mode Penginstalan
PrivilegesRequiredOverrideInstruction=Pilih mode penginstalan
PrivilegesRequiredOverrideText1=%1 dapat diinstal untuk semua pengguna (memerlukan hak istimewa administratif), atau hanya untuk Anda.
PrivilegesRequiredOverrideText2=%1 dapat diinstal hanya untuk Anda, atau untuk semua pengguna (memerlukan hak istimewa administratif).
PrivilegesRequiredOverrideAllUsers=Instal untuk &semua pengguna
PrivilegesRequiredOverrideAllUsersRecommended=Instal untuk &semua pengguna (disarankan)
PrivilegesRequiredOverrideCurrentUser=Instal &hanya untuk saya
PrivilegesRequiredOverrideCurrentUserRecommended=Instal &hanya untuk saya (disarankan)

; *** Misc. errors
ErrorCreatingDir=Penyiapan tidak dapat membuat direktori "%1"
ErrorTooManyFilesInDir=Tidak dapat membuat file di direktori "%1" karena direktori tersebut berisi terlalu banyak file

; *** Setup common messages
ExitSetupTitle=Keluar dari Penyiapan
ExitSetupMessage=Penyiapan belum selesai. Jika Anda keluar sekarang, program tidak akan diinstal.%n%nAnda dapat menjalankan Penyiapan lagi di lain waktu untuk menyelesaikan penginstalan.%n%nKeluar dari Penyiapan?
AboutSetupMenuItem=&Tentang Penyiapan...
AboutSetupTitle=Tentang Penyiapan
AboutSetupMessage=%1 versi %2%n%3%n%nHalaman beranda %1:%n%4
AboutSetupNote=
TranslatorNote=

; *** Buttons
ButtonBack=< &Kembali
ButtonNext=&Berikutnya >
ButtonInstall=&Instal
ButtonOK=OK
ButtonCancel=Batal
ButtonYes=&Ya
ButtonYesToAll=Ya untuk &Semua
ButtonNo=&Tidak
ButtonNoToAll=T&idak untuk Semua
ButtonFinish=&Selesai
ButtonBrowse=&Telusuri...
ButtonWizardBrowse=&Telusuri...
ButtonNewFolder=&Buat Folder Baru

; *** "Select Language" dialog messages
SelectLanguageTitle=Pilih Bahasa Penyiapan
SelectLanguageLabel=Pilih bahasa yang akan digunakan selama penginstalan.

; *** Common wizard text
ClickNext=Klik Berikutnya untuk melanjutkan, atau Batal untuk keluar dari Penyiapan.
BeveledLabel=
BrowseDialogTitle=Telusuri Folder
BrowseDialogLabel=Pilih folder dalam daftar di bawah ini, lalu klik OK.
NewFolderName=Folder Baru

; *** "Welcome" wizard page
WelcomeLabel1=Selamat Datang di Panduan Penyiapan [name]
WelcomeLabel2=Ini akan menginstal [name/ver] di komputer Anda.%n%nAnda disarankan untuk menutup semua aplikasi lain sebelum melanjutkan.

; *** "Password" wizard page
WizardPassword=Kata Sandi
PasswordLabel1=Penginstalan ini dilindungi kata sandi.
PasswordLabel3=Harap masukkan kata sandi, lalu klik Berikutnya untuk melanjutkan. Kata sandi peka huruf besar/kecil.
PasswordEditLabel=Kata &sandi:
IncorrectPassword=Kata sandi yang Anda masukkan salah. Harap coba lagi.

; *** "License Agreement" wizard page
WizardLicense=Perjanjian Lisensi
LicenseLabel=Harap baca informasi penting berikut sebelum melanjutkan.
LicenseLabel3=Harap baca Perjanjian Lisensi berikut. Anda harus menerima ketentuan perjanjian ini sebelum melanjutkan penginstalan.
LicenseAccepted=Saya &menerima perjanjian ini
LicenseNotAccepted=Saya &tidak menerima perjanjian ini

; *** "Information" wizard pages
WizardInfoBefore=Informasi
InfoBeforeLabel=Harap baca informasi penting berikut sebelum melanjutkan.
InfoBeforeClickLabel=Jika Anda sudah siap melanjutkan Penyiapan, klik Berikutnya.
WizardInfoAfter=Informasi
InfoAfterLabel=Harap baca informasi penting berikut sebelum melanjutkan.
InfoAfterClickLabel=Jika Anda sudah siap melanjutkan Penyiapan, klik Berikutnya.

; *** "User Information" wizard page
WizardUserInfo=Informasi Pengguna
UserInfoDesc=Harap masukkan informasi Anda.
UserInfoName=&Nama Pengguna:
UserInfoOrg=&Organisasi:
UserInfoSerial=Nomor &Seri:
UserInfoNameRequired=Anda harus memasukkan nama.

; *** "Select Destination Location" wizard page
WizardSelectDir=Pilih Lokasi Tujuan
SelectDirDesc=Di mana [name] harus diinstal?
SelectDirLabel3=Penyiapan akan menginstal [name] ke dalam folder berikut.
SelectDirBrowseLabel=Untuk melanjutkan, klik Berikutnya. Jika Anda ingin memilih folder lain, klik Telusuri.
DiskSpaceGBLabel=Diperlukan ruang disk kosong minimal [gb] GB.
DiskSpaceMBLabel=Diperlukan ruang disk kosong minimal [mb] MB.
CannotInstallToNetworkDrive=Penyiapan tidak dapat menginstal ke drive jaringan.
CannotInstallToUNCPath=Penyiapan tidak dapat menginstal ke jalur UNC.
InvalidPath=Anda harus memasukkan jalur lengkap dengan huruf drive; misalnya:%n%nC:\APP%n%natau jalur UNC dalam bentuk:%n%n\\server\share
InvalidDrive=Drive atau folder bersama UNC yang Anda pilih tidak ada atau tidak dapat diakses. Harap pilih yang lain.
DiskSpaceWarningTitle=Ruang Disk Tidak Cukup
DiskSpaceWarning=Penyiapan memerlukan ruang kosong minimal %1 KB untuk menginstal, tetapi drive yang dipilih hanya memiliki %2 KB yang tersedia.%n%nApakah Anda tetap ingin melanjutkan?
DirNameTooLong=Nama folder atau jalur terlalu panjang.
InvalidDirName=Nama folder tidak valid.
BadDirName32=Nama folder tidak boleh berisi karakter berikut:%n%n%1
DirExistsTitle=Folder Sudah Ada
DirExists=Folder:%n%n%1%n%nsudah ada. Apakah Anda tetap ingin menginstal ke folder tersebut?
DirDoesntExistTitle=Folder Tidak Ada
DirDoesntExist=Folder:%n%n%1%n%ntidak ada. Apakah Anda ingin folder tersebut dibuat?

; *** "Select Components" wizard page
WizardSelectComponents=Pilih Komponen
SelectComponentsDesc=Komponen mana yang harus diinstal?
SelectComponentsLabel2=Pilih komponen yang ingin Anda instal; hapus centang komponen yang tidak ingin Anda instal. Klik Berikutnya jika Anda sudah siap melanjutkan.
FullInstallation=Penginstalan lengkap
; if possible don't translate 'Compact' as 'Minimal' (I mean 'Minimal' in your language)
CompactInstallation=Penginstalan ringkas
CustomInstallation=Penginstalan kustom
NoUninstallWarningTitle=Komponen Sudah Ada
NoUninstallWarning=Penyiapan mendeteksi bahwa komponen berikut sudah diinstal di komputer Anda:%n%n%1%n%nMembatalkan pilihan komponen ini tidak akan menghapus instalannya.%n%nApakah Anda tetap ingin melanjutkan?
ComponentSize1=%1 KB
ComponentSize2=%1 MB
ComponentsDiskSpaceGBLabel=Pilihan saat ini memerlukan ruang disk minimal [gb] GB.
ComponentsDiskSpaceMBLabel=Pilihan saat ini memerlukan ruang disk minimal [mb] MB.

; *** "Select Additional Tasks" wizard page
WizardSelectTasks=Pilih Tugas Tambahan
SelectTasksDesc=Tugas tambahan apa yang harus dilakukan?
SelectTasksLabel2=Pilih tugas tambahan yang Anda ingin dilakukan Penyiapan saat menginstal [name], lalu klik Berikutnya.

; *** "Select Start Menu Folder" wizard page
WizardSelectProgramGroup=Pilih Folder Menu Mulai
SelectStartMenuFolderDesc=Di mana Penyiapan harus menempatkan pintasan program?
SelectStartMenuFolderLabel3=Penyiapan akan membuat pintasan program di folder Menu Mulai berikut.
SelectStartMenuFolderBrowseLabel=Untuk melanjutkan, klik Berikutnya. Jika Anda ingin memilih folder lain, klik Telusuri.
MustEnterGroupName=Anda harus memasukkan nama folder.
GroupNameTooLong=Nama folder atau jalur terlalu panjang.
InvalidGroupName=Nama folder tidak valid.
BadGroupName=Nama folder tidak boleh berisi karakter berikut:%n%n%1
NoProgramGroupCheck2=&Jangan buat folder Menu Mulai

; *** "Ready to Install" wizard page
WizardReady=Siap Menginstal
ReadyLabel1=Penyiapan sekarang siap untuk mulai menginstal [name] di komputer Anda.
ReadyLabel2a=Klik Instal untuk melanjutkan penginstalan, atau klik Kembali jika Anda ingin meninjau atau mengubah pengaturan.
ReadyLabel2b=Klik Instal untuk melanjutkan penginstalan.
ReadyMemoUserInfo=Informasi pengguna:
ReadyMemoDir=Lokasi tujuan:
ReadyMemoType=Jenis penyiapan:
ReadyMemoComponents=Komponen yang dipilih:
ReadyMemoGroup=Folder Menu Mulai:
ReadyMemoTasks=Tugas tambahan:

; *** TDownloadWizardPage wizard page and DownloadTemporaryFile
DownloadingLabel2=Mengunduh file...
ButtonStopDownload=&Hentikan unduhan
StopDownload=Apakah Anda yakin ingin menghentikan unduhan?
ErrorDownloadAborted=Unduhan dibatalkan
ErrorDownloadFailed=Unduhan gagal: %1 %2
ErrorDownloadSizeFailed=Gagal mendapatkan ukuran: %1 %2
ErrorProgress=Kemajuan tidak valid: %1 dari %2
ErrorFileSize=Ukuran file tidak valid: diharapkan %1, ditemukan %2

; *** TExtractionWizardPage wizard page and ExtractArchive
ExtractingLabel=Mengekstrak file...
ButtonStopExtraction=&Hentikan ekstraksi
StopExtraction=Apakah Anda yakin ingin menghentikan ekstraksi?
ErrorExtractionAborted=Ekstraksi dibatalkan
ErrorExtractionFailed=Ekstraksi gagal: %1

; *** Archive extraction failure details
ArchiveIncorrectPassword=Kata sandi salah
ArchiveIsCorrupted=Arsip rusak
ArchiveUnsupportedFormat=Format arsip tidak didukung

; *** "Preparing to Install" wizard page
WizardPreparing=Bersiap Menginstal
PreparingDesc=Penyiapan sedang bersiap untuk menginstal [name] di komputer Anda.
PreviousInstallNotCompleted=Penginstalan/penghapusan program sebelumnya belum selesai. Anda perlu memulai ulang komputer untuk menyelesaikan penginstalan tersebut.%n%nSetelah memulai ulang komputer, jalankan Penyiapan lagi untuk menyelesaikan penginstalan [name].
CannotContinue=Penyiapan tidak dapat dilanjutkan. Harap klik Batal untuk keluar.
ApplicationsFound=Aplikasi berikut menggunakan file yang perlu diperbarui oleh Penyiapan. Anda disarankan untuk mengizinkan Penyiapan menutup aplikasi ini secara otomatis.
ApplicationsFound2=Aplikasi berikut menggunakan file yang perlu diperbarui oleh Penyiapan. Anda disarankan untuk mengizinkan Penyiapan menutup aplikasi ini secara otomatis. Setelah penginstalan selesai, Penyiapan akan mencoba memulai ulang aplikasi tersebut.
CloseApplications=&Tutup aplikasi secara otomatis
DontCloseApplications=&Jangan tutup aplikasi
ErrorCloseApplications=Penyiapan tidak dapat menutup semua aplikasi secara otomatis. Anda disarankan untuk menutup semua aplikasi yang menggunakan file yang perlu diperbarui oleh Penyiapan sebelum melanjutkan.
PrepareToInstallNeedsRestart=Penyiapan harus memulai ulang komputer Anda. Setelah memulai ulang komputer, jalankan Penyiapan lagi untuk menyelesaikan penginstalan [name].%n%nApakah Anda ingin memulai ulang sekarang?

; *** "Installing" wizard page
WizardInstalling=Menginstal
InstallingLabel=Harap tunggu selagi Penyiapan menginstal [name] di komputer Anda.

; *** "Setup Completed" wizard page
FinishedHeadingLabel=Menyelesaikan Panduan Penyiapan [name]
FinishedLabelNoIcons=Penyiapan telah selesai menginstal [name] di komputer Anda.
FinishedLabel=Penyiapan telah selesai menginstal [name] di komputer Anda. Aplikasi dapat dijalankan dengan memilih pintasan yang telah diinstal.
ClickFinish=Klik Selesai untuk keluar dari Penyiapan.
FinishedRestartLabel=Untuk menyelesaikan penginstalan [name], Penyiapan harus memulai ulang komputer Anda. Apakah Anda ingin memulai ulang sekarang?
FinishedRestartMessage=Untuk menyelesaikan penginstalan [name], Penyiapan harus memulai ulang komputer Anda.%n%nApakah Anda ingin memulai ulang sekarang?
ShowReadmeCheck=Ya, saya ingin melihat file README
YesRadio=&Ya, mulai ulang komputer sekarang
NoRadio=&Tidak, saya akan memulai ulang komputer nanti
; used for example as 'Run MyProg.exe'
RunEntryExec=Jalankan %1
; used for example as 'View Readme.txt'
RunEntryShellExec=Lihat %1

; *** "Setup Needs the Next Disk" stuff
ChangeDiskTitle=Penyiapan Memerlukan Disk Berikutnya
SelectDiskLabel2=Harap masukkan Disk %1 dan klik OK.%n%nJika file pada disk ini dapat ditemukan di folder selain yang ditampilkan di bawah ini, masukkan jalur yang benar atau klik Telusuri.
PathLabel=&Jalur:
FileNotInDir2=File "%1" tidak dapat ditemukan di "%2". Harap masukkan disk yang benar atau pilih folder lain.
SelectDirectoryLabel=Harap tentukan lokasi disk berikutnya.

; *** Installation phase messages
SetupAborted=Penyiapan tidak selesai.%n%nHarap perbaiki masalah tersebut dan jalankan Penyiapan lagi.
AbortRetryIgnoreSelectAction=Pilih tindakan
AbortRetryIgnoreRetry=&Coba lagi
AbortRetryIgnoreIgnore=&Abaikan kesalahan dan lanjutkan
AbortRetryIgnoreCancel=Batalkan penginstalan
RetryCancelSelectAction=Pilih tindakan
RetryCancelRetry=&Coba lagi
RetryCancelCancel=Batal

; *** Installation status messages
StatusClosingApplications=Menutup aplikasi...
StatusCreateDirs=Membuat direktori...
StatusExtractFiles=Mengekstrak file...
StatusDownloadFiles=Mengunduh file...
StatusCreateIcons=Membuat pintasan...
StatusCreateIniEntries=Membuat entri INI...
StatusCreateRegistryEntries=Membuat entri registri...
StatusRegisterFiles=Mendaftarkan file...
StatusSavingUninstall=Menyimpan informasi penghapusan instalan...
StatusRunProgram=Menyelesaikan penginstalan...
StatusRestartingApplications=Memulai ulang aplikasi...
StatusRollback=Mengembalikan perubahan...

; *** Misc. errors
ErrorInternal2=Kesalahan internal: %1
ErrorFunctionFailedNoCode=%1 gagal
ErrorFunctionFailed=%1 gagal; kode %2
ErrorFunctionFailedWithMessage=%1 gagal; kode %2.%n%3
ErrorExecutingProgram=Tidak dapat menjalankan file:%n%1

; *** Registry errors
ErrorRegOpenKey=Kesalahan saat membuka kunci registri:%n%1\%2
ErrorRegCreateKey=Kesalahan saat membuat kunci registri:%n%1\%2
ErrorRegWriteKey=Kesalahan saat menulis ke kunci registri:%n%1\%2

; *** INI errors
ErrorIniEntry=Kesalahan saat membuat entri INI di file "%1".

; *** File copying errors
FileAbortRetryIgnoreSkipNotRecommended=&Lewati file ini (tidak disarankan)
FileAbortRetryIgnoreIgnoreNotRecommended=&Abaikan kesalahan dan lanjutkan (tidak disarankan)
SourceIsCorrupted=File sumber rusak
SourceDoesntExist=File sumber "%1" tidak ada
SourceVerificationFailed=Verifikasi file sumber gagal: %1
VerificationSignatureDoesntExist=File tanda tangan "%1" tidak ada
VerificationSignatureInvalid=File tanda tangan "%1" tidak valid
VerificationKeyNotFound=File tanda tangan "%1" menggunakan kunci yang tidak dikenal
VerificationFileNameIncorrect=Nama file salah
VerificationFileTagIncorrect=Tag file salah
VerificationFileSizeIncorrect=Ukuran file salah
VerificationFileHashIncorrect=Hash file salah
ExistingFileReadOnly2=File yang ada tidak dapat diganti karena ditandai sebagai baca-saja.
ExistingFileReadOnlyRetry=&Hapus atribut baca-saja dan coba lagi
ExistingFileReadOnlyKeepExisting=&Pertahankan file yang ada
ErrorReadingExistingDest=Terjadi kesalahan saat mencoba membaca file yang ada:
FileExistsSelectAction=Pilih tindakan
FileExists2=File sudah ada.
FileExistsOverwriteExisting=&Timpa file yang ada
FileExistsKeepExisting=&Pertahankan file yang ada
FileExistsOverwriteOrKeepAll=&Lakukan ini untuk konflik berikutnya
ExistingFileNewerSelectAction=Pilih tindakan
ExistingFileNewer2=File yang ada lebih baru daripada file yang coba diinstal oleh Penyiapan.
ExistingFileNewerOverwriteExisting=&Timpa file yang ada
ExistingFileNewerKeepExisting=&Pertahankan file yang ada (disarankan)
ExistingFileNewerOverwriteOrKeepAll=&Lakukan ini untuk konflik berikutnya
ErrorChangingAttr=Terjadi kesalahan saat mencoba mengubah atribut file yang ada:
ErrorCreatingTemp=Terjadi kesalahan saat mencoba membuat file di direktori tujuan:
ErrorReadingSource=Terjadi kesalahan saat mencoba membaca file sumber:
ErrorCopying=Terjadi kesalahan saat mencoba menyalin file:
ErrorDownloading=Terjadi kesalahan saat mencoba mengunduh file:
ErrorExtracting=Terjadi kesalahan saat mencoba mengekstrak arsip:
ErrorReplacingExistingFile=Terjadi kesalahan saat mencoba mengganti file yang ada:
ErrorRestartReplace=RestartReplace gagal:
ErrorRenamingTemp=Terjadi kesalahan saat mencoba mengganti nama file di direktori tujuan:
ErrorRegisterServer=Tidak dapat mendaftarkan DLL/OCX: %1
ErrorRegSvr32Failed=RegSvr32 gagal dengan kode keluar %1
ErrorRegisterTypeLib=Tidak dapat mendaftarkan pustaka jenis: %1

; *** Uninstall display name markings
; used for example as 'My Program (32-bit)'
UninstallDisplayNameMark=%1 (%2)
; used for example as 'My Program (32-bit, All users)'
UninstallDisplayNameMarks=%1 (%2, %3)
UninstallDisplayNameMark32Bit=32-bit
UninstallDisplayNameMark64Bit=64-bit
UninstallDisplayNameMarkAllUsers=Semua pengguna
UninstallDisplayNameMarkCurrentUser=Pengguna saat ini

; *** Post-installation errors
ErrorOpeningReadme=Terjadi kesalahan saat mencoba membuka file README.
ErrorRestartingComputer=Penyiapan tidak dapat memulai ulang komputer. Harap lakukan secara manual.

; *** Uninstaller messages
UninstallNotFound=File "%1" tidak ada. Tidak dapat menghapus instalan.
UninstallOpenError=File "%1" tidak dapat dibuka. Tidak dapat menghapus instalan
UninstallUnsupportedVer=File log penghapusan instalan "%1" memiliki format yang tidak dikenali oleh versi penghapus instalan ini. Tidak dapat menghapus instalan
UninstallUnknownEntry=Entri yang tidak dikenal (%1) ditemukan di log penghapusan instalan
ConfirmUninstall=Apakah Anda yakin ingin menghapus %1 beserta semua komponennya secara menyeluruh?
UninstallOnlyOnWin64=Penginstalan ini hanya dapat dihapus di Windows 64-bit.
OnlyAdminCanUninstall=Penginstalan ini hanya dapat dihapus oleh pengguna dengan hak istimewa administratif.
UninstallStatusLabel=Harap tunggu selagi %1 dihapus dari komputer Anda.
UninstalledAll=%1 berhasil dihapus dari komputer Anda.
UninstalledMost=Penghapusan instalan %1 selesai.%n%nBeberapa elemen tidak dapat dihapus. Elemen tersebut dapat dihapus secara manual.
UninstalledAndNeedsRestart=Untuk menyelesaikan penghapusan instalan %1, komputer Anda harus dimulai ulang.%n%nApakah Anda ingin memulai ulang sekarang?
UninstallDataCorrupted=File "%1" rusak. Tidak dapat menghapus instalan

; *** Uninstallation phase messages
ConfirmDeleteSharedFileTitle=Hapus File Bersama?
ConfirmDeleteSharedFile2=Sistem menunjukkan bahwa file bersama berikut tidak lagi digunakan oleh program apa pun. Apakah Anda ingin Penghapus Instalan menghapus file bersama ini?%n%nJika masih ada program yang menggunakan file ini dan file ini dihapus, program tersebut mungkin tidak berfungsi dengan benar. Jika Anda tidak yakin, pilih Tidak. Membiarkan file ini di sistem Anda tidak akan menimbulkan masalah.
SharedFileNameLabel=Nama file:
SharedFileLocationLabel=Lokasi:
WizardUninstalling=Status Penghapusan Instalan
StatusUninstalling=Menghapus instalan %1...

; *** Shutdown block reasons
ShutdownBlockReasonInstallingApp=Menginstal %1.
ShutdownBlockReasonUninstallingApp=Menghapus instalan %1.

; The custom messages below aren't used by Setup itself, but if you make
; use of them in your scripts, you'll want to translate them.

[CustomMessages]

NameAndVersion=%1 versi %2
AdditionalIcons=Pintasan tambahan:
CreateDesktopIcon=Buat pintasan &desktop
CreateQuickLaunchIcon=Buat pintasan &Quick Launch
ProgramOnTheWeb=%1 di Web
UninstallProgram=Hapus instalan %1
LaunchProgram=Jalankan %1
AssocFileExtension=Kai&tkan %1 dengan ekstensi file %2
AssocingFileExtension=Mengaitkan %1 dengan ekstensi file %2...
AutoStartProgramGroupDescription=Startup:
AutoStartProgram=Mulai %1 secara otomatis
AddonHostProgramNotFound=%1 tidak dapat ditemukan di folder yang Anda pilih.%n%nApakah Anda tetap ingin melanjutkan?
