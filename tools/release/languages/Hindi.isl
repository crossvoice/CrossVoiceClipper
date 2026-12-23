; *** Inno Setup version 6.5.0+ Hindi messages, translated from Default.isl for CrossVoice Clipper ***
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
LanguageName=हिन्दी
LanguageID=$0439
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
SetupAppTitle=सेटअप
SetupWindowTitle=सेटअप - %1
UninstallAppTitle=अनइंस्टॉल
UninstallAppFullTitle=%1 अनइंस्टॉल

; *** Misc. common
InformationTitle=जानकारी
ConfirmTitle=पुष्टि करें
ErrorTitle=त्रुटि

; *** SetupLdr messages
SetupLdrStartupMessage=यह %1 को इंस्टॉल करेगा। क्या आप जारी रखना चाहते हैं?
LdrCannotCreateTemp=अस्थायी फ़ाइल नहीं बनाई जा सकी। सेटअप रद्द किया गया
LdrCannotExecTemp=अस्थायी निर्देशिका में फ़ाइल नहीं चलाई जा सकी। सेटअप रद्द किया गया
HelpTextNote=

; *** Startup error messages
LastErrorMessage=%1।%n%nत्रुटि %2: %3
SetupFileMissing=इंस्टॉलेशन निर्देशिका में फ़ाइल %1 मौजूद नहीं है। कृपया समस्या ठीक करें या प्रोग्राम की नई प्रति प्राप्त करें।
SetupFileCorrupt=सेटअप फ़ाइलें दूषित हैं। कृपया प्रोग्राम की नई प्रति प्राप्त करें।
SetupFileCorruptOrWrongVer=सेटअप फ़ाइलें दूषित हैं, या सेटअप के इस संस्करण के साथ असंगत हैं। कृपया समस्या ठीक करें या प्रोग्राम की नई प्रति प्राप्त करें।
InvalidParameter=कमांड लाइन पर एक अमान्य पैरामीटर दिया गया था:%n%n%1
SetupAlreadyRunning=सेटअप पहले से चल रहा है।
WindowsVersionNotSupported=यह प्रोग्राम आपके कंप्यूटर पर चल रहे Windows के संस्करण का समर्थन नहीं करता है।
WindowsServicePackRequired=इस प्रोग्राम के लिए %1 सर्विस पैक %2 या उसके बाद का संस्करण आवश्यक है।
NotOnThisPlatform=यह प्रोग्राम %1 पर नहीं चलेगा।
OnlyOnThisPlatform=यह प्रोग्राम %1 पर ही चलाया जाना चाहिए।
OnlyOnTheseArchitectures=यह प्रोग्राम केवल निम्न प्रोसेसर आर्किटेक्चर के लिए डिज़ाइन किए गए Windows संस्करणों पर ही इंस्टॉल किया जा सकता है:%n%n%1
WinVersionTooLowError=इस प्रोग्राम के लिए %1 संस्करण %2 या उसके बाद का संस्करण आवश्यक है।
WinVersionTooHighError=यह प्रोग्राम %1 संस्करण %2 या उसके बाद के संस्करण पर इंस्टॉल नहीं किया जा सकता।
AdminPrivilegesRequired=इस प्रोग्राम को इंस्टॉल करते समय आपको व्यवस्थापक के रूप में लॉग इन होना चाहिए।
PowerUserPrivilegesRequired=इस प्रोग्राम को इंस्टॉल करते समय आपको व्यवस्थापक के रूप में या Power Users समूह के सदस्य के रूप में लॉग इन होना चाहिए।
SetupAppRunningError=सेटअप ने पाया है कि %1 अभी चल रहा है।%n%nकृपया अभी इसके सभी इंस्टेंस बंद करें, फिर जारी रखने के लिए "ठीक" क्लिक करें, या बाहर निकलने के लिए "रद्द करें" क्लिक करें।
UninstallAppRunningError=अनइंस्टॉलर ने पाया है कि %1 अभी चल रहा है।%n%nकृपया अभी इसके सभी इंस्टेंस बंद करें, फिर जारी रखने के लिए "ठीक" क्लिक करें, या बाहर निकलने के लिए "रद्द करें" क्लिक करें।

; *** Startup questions
PrivilegesRequiredOverrideTitle=सेटअप इंस्टॉल मोड चुनें
PrivilegesRequiredOverrideInstruction=इंस्टॉल मोड चुनें
PrivilegesRequiredOverrideText1=%1 को सभी उपयोगकर्ताओं के लिए (व्यवस्थापकीय विशेषाधिकार आवश्यक), या केवल आपके लिए इंस्टॉल किया जा सकता है।
PrivilegesRequiredOverrideText2=%1 को केवल आपके लिए, या सभी उपयोगकर्ताओं के लिए (व्यवस्थापकीय विशेषाधिकार आवश्यक) इंस्टॉल किया जा सकता है।
PrivilegesRequiredOverrideAllUsers=सभी उपयोगकर्ताओं के लिए इंस्टॉल करें (&A)
PrivilegesRequiredOverrideAllUsersRecommended=सभी उपयोगकर्ताओं के लिए इंस्टॉल करें (&A) (अनुशंसित)
PrivilegesRequiredOverrideCurrentUser=केवल मेरे लिए इंस्टॉल करें (&M)
PrivilegesRequiredOverrideCurrentUserRecommended=केवल मेरे लिए इंस्टॉल करें (&M) (अनुशंसित)

; *** Misc. errors
ErrorCreatingDir=सेटअप निर्देशिका "%1" नहीं बना सका
ErrorTooManyFilesInDir=निर्देशिका "%1" में फ़ाइल नहीं बनाई जा सकी क्योंकि उसमें बहुत अधिक फ़ाइलें हैं

; *** Setup common messages
ExitSetupTitle=सेटअप से बाहर निकलें
ExitSetupMessage=सेटअप पूर्ण नहीं हुआ है। यदि आप अभी बाहर निकलते हैं, तो प्रोग्राम इंस्टॉल नहीं होगा।%n%nइंस्टॉलेशन पूर्ण करने के लिए आप किसी अन्य समय सेटअप फिर से चला सकते हैं।%n%nसेटअप से बाहर निकलें?
AboutSetupMenuItem=सेटअप के बारे में (&A)...
AboutSetupTitle=सेटअप के बारे में
AboutSetupMessage=%1 संस्करण %2%n%3%n%n%1 होम पेज:%n%4
AboutSetupNote=
TranslatorNote=

; *** Buttons
ButtonBack=< वापस (&B)
ButtonNext=अगला (&N) >
ButtonInstall=इंस्टॉल करें (&I)
ButtonOK=ठीक
ButtonCancel=रद्द करें
ButtonYes=हाँ (&Y)
ButtonYesToAll=सभी के लिए हाँ (&A)
ButtonNo=नहीं (&N)
ButtonNoToAll=सभी के लिए नहीं (&O)
ButtonFinish=समाप्त करें (&F)
ButtonBrowse=ब्राउज़ करें (&B)...
ButtonWizardBrowse=ब्राउज़ करें (&R)...
ButtonNewFolder=नया फ़ोल्डर बनाएँ (&M)

; *** "Select Language" dialog messages
SelectLanguageTitle=सेटअप भाषा चुनें
SelectLanguageLabel=इंस्टॉलेशन के दौरान उपयोग की जाने वाली भाषा चुनें।

; *** Common wizard text
ClickNext=जारी रखने के लिए "अगला" क्लिक करें, या सेटअप से बाहर निकलने के लिए "रद्द करें" क्लिक करें।
BeveledLabel=
BrowseDialogTitle=फ़ोल्डर के लिए ब्राउज़ करें
BrowseDialogLabel=नीचे दी गई सूची में एक फ़ोल्डर चुनें, फिर "ठीक" क्लिक करें।
NewFolderName=नया फ़ोल्डर

; *** "Welcome" wizard page
WelcomeLabel1=[name] सेटअप विज़ार्ड में आपका स्वागत है
WelcomeLabel2=यह आपके कंप्यूटर पर [name/ver] इंस्टॉल करेगा।%n%nजारी रखने से पहले अन्य सभी ऐप्लिकेशन बंद करने की अनुशंसा की जाती है।

; *** "Password" wizard page
WizardPassword=पासवर्ड
PasswordLabel1=यह इंस्टॉलेशन पासवर्ड से सुरक्षित है।
PasswordLabel3=कृपया पासवर्ड दर्ज करें, फिर जारी रखने के लिए "अगला" क्लिक करें। पासवर्ड केस-संवेदी होते हैं।
PasswordEditLabel=पासवर्ड (&P):
IncorrectPassword=आपके द्वारा दर्ज किया गया पासवर्ड सही नहीं है। कृपया फिर से प्रयास करें।

; *** "License Agreement" wizard page
WizardLicense=लाइसेंस अनुबंध
LicenseLabel=कृपया जारी रखने से पहले निम्न महत्वपूर्ण जानकारी पढ़ें।
LicenseLabel3=कृपया निम्न लाइसेंस अनुबंध पढ़ें। इंस्टॉलेशन जारी रखने से पहले आपको इस अनुबंध की शर्तें स्वीकार करनी होंगी।
LicenseAccepted=मुझे अनुबंध स्वीकार है (&A)
LicenseNotAccepted=मुझे अनुबंध स्वीकार नहीं है (&D)

; *** "Information" wizard pages
WizardInfoBefore=जानकारी
InfoBeforeLabel=कृपया जारी रखने से पहले निम्न महत्वपूर्ण जानकारी पढ़ें।
InfoBeforeClickLabel=जब आप सेटअप जारी रखने के लिए तैयार हों, तो "अगला" क्लिक करें।
WizardInfoAfter=जानकारी
InfoAfterLabel=कृपया जारी रखने से पहले निम्न महत्वपूर्ण जानकारी पढ़ें।
InfoAfterClickLabel=जब आप सेटअप जारी रखने के लिए तैयार हों, तो "अगला" क्लिक करें।

; *** "User Information" wizard page
WizardUserInfo=उपयोगकर्ता जानकारी
UserInfoDesc=कृपया अपनी जानकारी दर्ज करें।
UserInfoName=उपयोगकर्ता नाम (&U):
UserInfoOrg=संगठन (&O):
UserInfoSerial=सीरियल नंबर (&S):
UserInfoNameRequired=आपको एक नाम दर्ज करना होगा।

; *** "Select Destination Location" wizard page
WizardSelectDir=गंतव्य स्थान चुनें
SelectDirDesc=[name] को कहाँ इंस्टॉल किया जाना चाहिए?
SelectDirLabel3=सेटअप [name] को निम्न फ़ोल्डर में इंस्टॉल करेगा।
SelectDirBrowseLabel=जारी रखने के लिए "अगला" क्लिक करें। यदि आप कोई अन्य फ़ोल्डर चुनना चाहते हैं, तो "ब्राउज़ करें" क्लिक करें।
DiskSpaceGBLabel=कम से कम [gb] GB खाली डिस्क स्थान आवश्यक है।
DiskSpaceMBLabel=कम से कम [mb] MB खाली डिस्क स्थान आवश्यक है।
CannotInstallToNetworkDrive=सेटअप नेटवर्क ड्राइव पर इंस्टॉल नहीं कर सकता।
CannotInstallToUNCPath=सेटअप UNC पथ पर इंस्टॉल नहीं कर सकता।
InvalidPath=आपको ड्राइव अक्षर के साथ पूरा पथ दर्ज करना होगा; उदाहरण के लिए:%n%nC:\APP%n%nया इस रूप में एक UNC पथ:%n%n\\server\share
InvalidDrive=आपके द्वारा चुनी गई ड्राइव या UNC शेयर मौजूद नहीं है या उस तक पहुँचा नहीं जा सकता। कृपया कोई अन्य चुनें।
DiskSpaceWarningTitle=पर्याप्त डिस्क स्थान नहीं है
DiskSpaceWarning=सेटअप को इंस्टॉल करने के लिए कम से कम %1 KB खाली स्थान चाहिए, लेकिन चुनी गई ड्राइव पर केवल %2 KB उपलब्ध है।%n%nक्या आप फिर भी जारी रखना चाहते हैं?
DirNameTooLong=फ़ोल्डर का नाम या पथ बहुत लंबा है।
InvalidDirName=फ़ोल्डर का नाम मान्य नहीं है।
BadDirName32=फ़ोल्डर के नाम में निम्न में से कोई भी वर्ण नहीं हो सकता:%n%n%1
DirExistsTitle=फ़ोल्डर मौजूद है
DirExists=फ़ोल्डर:%n%n%1%n%nपहले से मौजूद है। क्या आप फिर भी उसी फ़ोल्डर में इंस्टॉल करना चाहते हैं?
DirDoesntExistTitle=फ़ोल्डर मौजूद नहीं है
DirDoesntExist=फ़ोल्डर:%n%n%1%n%nमौजूद नहीं है। क्या आप चाहते हैं कि फ़ोल्डर बनाया जाए?

; *** "Select Components" wizard page
WizardSelectComponents=घटक चुनें
SelectComponentsDesc=कौन-से घटक इंस्टॉल किए जाने चाहिए?
SelectComponentsLabel2=वे घटक चुनें जिन्हें आप इंस्टॉल करना चाहते हैं; जिन घटकों को आप इंस्टॉल नहीं करना चाहते, उनका चयन हटा दें। जब आप जारी रखने के लिए तैयार हों, तो "अगला" क्लिक करें।
FullInstallation=पूर्ण इंस्टॉलेशन
; if possible don't translate 'Compact' as 'Minimal' (I mean 'Minimal' in your language)
CompactInstallation=संक्षिप्त इंस्टॉलेशन
CustomInstallation=कस्टम इंस्टॉलेशन
NoUninstallWarningTitle=घटक मौजूद हैं
NoUninstallWarning=सेटअप ने पाया है कि निम्न घटक आपके कंप्यूटर पर पहले से इंस्टॉल हैं:%n%n%1%n%nइन घटकों का चयन हटाने से वे अनइंस्टॉल नहीं होंगे।%n%nक्या आप फिर भी जारी रखना चाहते हैं?
ComponentSize1=%1 KB
ComponentSize2=%1 MB
ComponentsDiskSpaceGBLabel=वर्तमान चयन के लिए कम से कम [gb] GB डिस्क स्थान आवश्यक है।
ComponentsDiskSpaceMBLabel=वर्तमान चयन के लिए कम से कम [mb] MB डिस्क स्थान आवश्यक है।

; *** "Select Additional Tasks" wizard page
WizardSelectTasks=अतिरिक्त कार्य चुनें
SelectTasksDesc=कौन-से अतिरिक्त कार्य किए जाने चाहिए?
SelectTasksLabel2=वे अतिरिक्त कार्य चुनें जो आप चाहते हैं कि सेटअप [name] इंस्टॉल करते समय करे, फिर "अगला" क्लिक करें।

; *** "Select Start Menu Folder" wizard page
WizardSelectProgramGroup=प्रारंभ मेनू फ़ोल्डर चुनें
SelectStartMenuFolderDesc=सेटअप को प्रोग्राम के शॉर्टकट कहाँ रखने चाहिए?
SelectStartMenuFolderLabel3=सेटअप प्रोग्राम के शॉर्टकट निम्न प्रारंभ मेनू फ़ोल्डर में बनाएगा।
SelectStartMenuFolderBrowseLabel=जारी रखने के लिए "अगला" क्लिक करें। यदि आप कोई अन्य फ़ोल्डर चुनना चाहते हैं, तो "ब्राउज़ करें" क्लिक करें।
MustEnterGroupName=आपको एक फ़ोल्डर नाम दर्ज करना होगा।
GroupNameTooLong=फ़ोल्डर का नाम या पथ बहुत लंबा है।
InvalidGroupName=फ़ोल्डर का नाम मान्य नहीं है।
BadGroupName=फ़ोल्डर के नाम में निम्न में से कोई भी वर्ण नहीं हो सकता:%n%n%1
NoProgramGroupCheck2=प्रारंभ मेनू फ़ोल्डर न बनाएँ (&D)

; *** "Ready to Install" wizard page
WizardReady=इंस्टॉल करने के लिए तैयार
ReadyLabel1=सेटअप अब आपके कंप्यूटर पर [name] इंस्टॉल करना शुरू करने के लिए तैयार है।
ReadyLabel2a=इंस्टॉलेशन जारी रखने के लिए "इंस्टॉल करें" क्लिक करें, या यदि आप किसी सेटिंग की समीक्षा करना या उसे बदलना चाहते हैं, तो "वापस" क्लिक करें।
ReadyLabel2b=इंस्टॉलेशन जारी रखने के लिए "इंस्टॉल करें" क्लिक करें।
ReadyMemoUserInfo=उपयोगकर्ता जानकारी:
ReadyMemoDir=गंतव्य स्थान:
ReadyMemoType=सेटअप प्रकार:
ReadyMemoComponents=चयनित घटक:
ReadyMemoGroup=प्रारंभ मेनू फ़ोल्डर:
ReadyMemoTasks=अतिरिक्त कार्य:

; *** TDownloadWizardPage wizard page and DownloadTemporaryFile
DownloadingLabel2=फ़ाइलें डाउनलोड की जा रही हैं...
ButtonStopDownload=डाउनलोड रोकें (&S)
StopDownload=क्या आप वाकई डाउनलोड रोकना चाहते हैं?
ErrorDownloadAborted=डाउनलोड रद्द किया गया
ErrorDownloadFailed=डाउनलोड विफल रहा: %1 %2
ErrorDownloadSizeFailed=आकार प्राप्त करना विफल रहा: %1 %2
ErrorProgress=अमान्य प्रगति: %2 में से %1
ErrorFileSize=अमान्य फ़ाइल आकार: अपेक्षित %1, मिला %2

; *** TExtractionWizardPage wizard page and ExtractArchive
ExtractingLabel=फ़ाइलें निकाली जा रही हैं...
ButtonStopExtraction=निष्कर्षण रोकें (&S)
StopExtraction=क्या आप वाकई निष्कर्षण रोकना चाहते हैं?
ErrorExtractionAborted=निष्कर्षण रद्द किया गया
ErrorExtractionFailed=निष्कर्षण विफल रहा: %1

; *** Archive extraction failure details
ArchiveIncorrectPassword=पासवर्ड गलत है
ArchiveIsCorrupted=संग्रह दूषित है
ArchiveUnsupportedFormat=संग्रह का स्वरूप समर्थित नहीं है

; *** "Preparing to Install" wizard page
WizardPreparing=इंस्टॉल करने की तैयारी
PreparingDesc=सेटअप आपके कंप्यूटर पर [name] इंस्टॉल करने की तैयारी कर रहा है।
PreviousInstallNotCompleted=पिछले प्रोग्राम का इंस्टॉलेशन/निष्कासन पूर्ण नहीं हुआ था। उस इंस्टॉलेशन को पूर्ण करने के लिए आपको अपना कंप्यूटर पुनः प्रारंभ करना होगा।%n%nअपना कंप्यूटर पुनः प्रारंभ करने के बाद, [name] का इंस्टॉलेशन पूर्ण करने के लिए सेटअप फिर से चलाएँ।
CannotContinue=सेटअप जारी नहीं रह सकता। कृपया बाहर निकलने के लिए "रद्द करें" क्लिक करें।
ApplicationsFound=निम्न ऐप्लिकेशन उन फ़ाइलों का उपयोग कर रहे हैं जिन्हें सेटअप द्वारा अपडेट किया जाना है। यह अनुशंसा की जाती है कि आप सेटअप को इन ऐप्लिकेशन को स्वचालित रूप से बंद करने दें।
ApplicationsFound2=निम्न ऐप्लिकेशन उन फ़ाइलों का उपयोग कर रहे हैं जिन्हें सेटअप द्वारा अपडेट किया जाना है। यह अनुशंसा की जाती है कि आप सेटअप को इन ऐप्लिकेशन को स्वचालित रूप से बंद करने दें। इंस्टॉलेशन पूर्ण होने के बाद, सेटअप ऐप्लिकेशन को पुनः प्रारंभ करने का प्रयास करेगा।
CloseApplications=ऐप्लिकेशन स्वचालित रूप से बंद करें (&A)
DontCloseApplications=ऐप्लिकेशन बंद न करें (&D)
ErrorCloseApplications=सेटअप सभी ऐप्लिकेशन को स्वचालित रूप से बंद नहीं कर सका। यह अनुशंसा की जाती है कि जारी रखने से पहले आप उन सभी ऐप्लिकेशन को बंद कर दें जो ऐसी फ़ाइलों का उपयोग कर रहे हैं जिन्हें सेटअप द्वारा अपडेट किया जाना है।
PrepareToInstallNeedsRestart=सेटअप को आपका कंप्यूटर पुनः प्रारंभ करना होगा। अपना कंप्यूटर पुनः प्रारंभ करने के बाद, [name] का इंस्टॉलेशन पूर्ण करने के लिए सेटअप फिर से चलाएँ।%n%nक्या आप अभी पुनः प्रारंभ करना चाहते हैं?

; *** "Installing" wizard page
WizardInstalling=इंस्टॉल हो रहा है
InstallingLabel=कृपया प्रतीक्षा करें, सेटअप आपके कंप्यूटर पर [name] इंस्टॉल कर रहा है।

; *** "Setup Completed" wizard page
FinishedHeadingLabel=[name] सेटअप विज़ार्ड पूर्ण हो रहा है
FinishedLabelNoIcons=सेटअप ने आपके कंप्यूटर पर [name] इंस्टॉल करना पूर्ण कर लिया है।
FinishedLabel=सेटअप ने आपके कंप्यूटर पर [name] इंस्टॉल करना पूर्ण कर लिया है। इंस्टॉल किए गए शॉर्टकट चुनकर ऐप्लिकेशन लॉन्च किया जा सकता है।
ClickFinish=सेटअप से बाहर निकलने के लिए "समाप्त करें" क्लिक करें।
FinishedRestartLabel=[name] का इंस्टॉलेशन पूर्ण करने के लिए, सेटअप को आपका कंप्यूटर पुनः प्रारंभ करना होगा। क्या आप अभी पुनः प्रारंभ करना चाहते हैं?
FinishedRestartMessage=[name] का इंस्टॉलेशन पूर्ण करने के लिए, सेटअप को आपका कंप्यूटर पुनः प्रारंभ करना होगा।%n%nक्या आप अभी पुनः प्रारंभ करना चाहते हैं?
ShowReadmeCheck=हाँ, README फ़ाइल दिखाएँ
YesRadio=हाँ, कंप्यूटर को अभी पुनः प्रारंभ करें (&Y)
NoRadio=नहीं, कंप्यूटर को बाद में स्वयं पुनः प्रारंभ करें (&N)
; used for example as 'Run MyProg.exe'
RunEntryExec=%1 चलाएँ
; used for example as 'View Readme.txt'
RunEntryShellExec=%1 देखें

; *** "Setup Needs the Next Disk" stuff
ChangeDiskTitle=सेटअप को अगली डिस्क चाहिए
SelectDiskLabel2=कृपया डिस्क %1 डालें और "ठीक" क्लिक करें।%n%nयदि इस डिस्क की फ़ाइलें नीचे दिखाए गए फ़ोल्डर के अलावा किसी अन्य फ़ोल्डर में मिल सकती हैं, तो सही पथ दर्ज करें या "ब्राउज़ करें" क्लिक करें।
PathLabel=पथ (&P):
FileNotInDir2=फ़ाइल "%1" को "%2" में नहीं ढूँढा जा सका। कृपया सही डिस्क डालें या कोई अन्य फ़ोल्डर चुनें।
SelectDirectoryLabel=कृपया अगली डिस्क का स्थान निर्दिष्ट करें।

; *** Installation phase messages
SetupAborted=सेटअप पूर्ण नहीं हुआ।%n%nकृपया समस्या ठीक करें और सेटअप फिर से चलाएँ।
AbortRetryIgnoreSelectAction=कार्रवाई चुनें
AbortRetryIgnoreRetry=फिर से प्रयास करें (&T)
AbortRetryIgnoreIgnore=त्रुटि को अनदेखा करें और जारी रखें (&I)
AbortRetryIgnoreCancel=इंस्टॉलेशन रद्द करें
RetryCancelSelectAction=कार्रवाई चुनें
RetryCancelRetry=फिर से प्रयास करें (&T)
RetryCancelCancel=रद्द करें

; *** Installation status messages
StatusClosingApplications=ऐप्लिकेशन बंद किए जा रहे हैं...
StatusCreateDirs=निर्देशिकाएँ बनाई जा रही हैं...
StatusExtractFiles=फ़ाइलें निकाली जा रही हैं...
StatusDownloadFiles=फ़ाइलें डाउनलोड की जा रही हैं...
StatusCreateIcons=शॉर्टकट बनाए जा रहे हैं...
StatusCreateIniEntries=INI प्रविष्टियाँ बनाई जा रही हैं...
StatusCreateRegistryEntries=रजिस्ट्री प्रविष्टियाँ बनाई जा रही हैं...
StatusRegisterFiles=फ़ाइलें पंजीकृत की जा रही हैं...
StatusSavingUninstall=अनइंस्टॉल जानकारी सहेजी जा रही है...
StatusRunProgram=इंस्टॉलेशन समाप्त किया जा रहा है...
StatusRestartingApplications=ऐप्लिकेशन पुनः प्रारंभ किए जा रहे हैं...
StatusRollback=परिवर्तन वापस लिए जा रहे हैं...

; *** Misc. errors
ErrorInternal2=आंतरिक त्रुटि: %1
ErrorFunctionFailedNoCode=%1 विफल रहा
ErrorFunctionFailed=%1 विफल रहा; कोड %2
ErrorFunctionFailedWithMessage=%1 विफल रहा; कोड %2।%n%3
ErrorExecutingProgram=फ़ाइल नहीं चलाई जा सकी:%n%1

; *** Registry errors
ErrorRegOpenKey=रजिस्ट्री कुंजी खोलने में त्रुटि:%n%1\%2
ErrorRegCreateKey=रजिस्ट्री कुंजी बनाने में त्रुटि:%n%1\%2
ErrorRegWriteKey=रजिस्ट्री कुंजी में लिखने में त्रुटि:%n%1\%2

; *** INI errors
ErrorIniEntry=फ़ाइल "%1" में INI प्रविष्टि बनाने में त्रुटि।

; *** File copying errors
FileAbortRetryIgnoreSkipNotRecommended=यह फ़ाइल छोड़ें (&S) (अनुशंसित नहीं)
FileAbortRetryIgnoreIgnoreNotRecommended=त्रुटि को अनदेखा करें और जारी रखें (&I) (अनुशंसित नहीं)
SourceIsCorrupted=स्रोत फ़ाइल दूषित है
SourceDoesntExist=स्रोत फ़ाइल "%1" मौजूद नहीं है
SourceVerificationFailed=स्रोत फ़ाइल का सत्यापन विफल रहा: %1
VerificationSignatureDoesntExist=हस्ताक्षर फ़ाइल "%1" मौजूद नहीं है
VerificationSignatureInvalid=हस्ताक्षर फ़ाइल "%1" अमान्य है
VerificationKeyNotFound=हस्ताक्षर फ़ाइल "%1" एक अज्ञात कुंजी का उपयोग करती है
VerificationFileNameIncorrect=फ़ाइल का नाम गलत है
VerificationFileTagIncorrect=फ़ाइल का टैग गलत है
VerificationFileSizeIncorrect=फ़ाइल का आकार गलत है
VerificationFileHashIncorrect=फ़ाइल का हैश गलत है
ExistingFileReadOnly2=मौजूदा फ़ाइल को बदला नहीं जा सका क्योंकि वह केवल-पढ़ने के लिए चिह्नित है।
ExistingFileReadOnlyRetry=केवल-पढ़ने की विशेषता हटाएँ और फिर से प्रयास करें (&R)
ExistingFileReadOnlyKeepExisting=मौजूदा फ़ाइल रखें (&K)
ErrorReadingExistingDest=मौजूदा फ़ाइल पढ़ने का प्रयास करते समय एक त्रुटि हुई:
FileExistsSelectAction=कार्रवाई चुनें
FileExists2=फ़ाइल पहले से मौजूद है।
FileExistsOverwriteExisting=मौजूदा फ़ाइल को अधिलेखित करें (&O)
FileExistsKeepExisting=मौजूदा फ़ाइल रखें (&K)
FileExistsOverwriteOrKeepAll=अगले विरोधों के लिए भी यही करें (&D)
ExistingFileNewerSelectAction=कार्रवाई चुनें
ExistingFileNewer2=मौजूदा फ़ाइल उस फ़ाइल से नई है जिसे सेटअप इंस्टॉल करने का प्रयास कर रहा है।
ExistingFileNewerOverwriteExisting=मौजूदा फ़ाइल को अधिलेखित करें (&O)
ExistingFileNewerKeepExisting=मौजूदा फ़ाइल रखें (&K) (अनुशंसित)
ExistingFileNewerOverwriteOrKeepAll=अगले विरोधों के लिए भी यही करें (&D)
ErrorChangingAttr=मौजूदा फ़ाइल की विशेषताएँ बदलने का प्रयास करते समय एक त्रुटि हुई:
ErrorCreatingTemp=गंतव्य निर्देशिका में फ़ाइल बनाने का प्रयास करते समय एक त्रुटि हुई:
ErrorReadingSource=स्रोत फ़ाइल पढ़ने का प्रयास करते समय एक त्रुटि हुई:
ErrorCopying=फ़ाइल कॉपी करने का प्रयास करते समय एक त्रुटि हुई:
ErrorDownloading=फ़ाइल डाउनलोड करने का प्रयास करते समय एक त्रुटि हुई:
ErrorExtracting=संग्रह निकालने का प्रयास करते समय एक त्रुटि हुई:
ErrorReplacingExistingFile=मौजूदा फ़ाइल को बदलने का प्रयास करते समय एक त्रुटि हुई:
ErrorRestartReplace=RestartReplace विफल रहा:
ErrorRenamingTemp=गंतव्य निर्देशिका में फ़ाइल का नाम बदलने का प्रयास करते समय एक त्रुटि हुई:
ErrorRegisterServer=DLL/OCX पंजीकृत नहीं किया जा सका: %1
ErrorRegSvr32Failed=RegSvr32 निकास कोड %1 के साथ विफल रहा
ErrorRegisterTypeLib=प्रकार लाइब्रेरी पंजीकृत नहीं की जा सकी: %1

; *** Uninstall display name markings
; used for example as 'My Program (32-bit)'
UninstallDisplayNameMark=%1 (%2)
; used for example as 'My Program (32-bit, All users)'
UninstallDisplayNameMarks=%1 (%2, %3)
UninstallDisplayNameMark32Bit=32-बिट
UninstallDisplayNameMark64Bit=64-बिट
UninstallDisplayNameMarkAllUsers=सभी उपयोगकर्ता
UninstallDisplayNameMarkCurrentUser=वर्तमान उपयोगकर्ता

; *** Post-installation errors
ErrorOpeningReadme=README फ़ाइल खोलने का प्रयास करते समय एक त्रुटि हुई।
ErrorRestartingComputer=सेटअप कंप्यूटर को पुनः प्रारंभ नहीं कर सका। कृपया इसे मैन्युअल रूप से करें।

; *** Uninstaller messages
UninstallNotFound=फ़ाइल "%1" मौजूद नहीं है। अनइंस्टॉल नहीं किया जा सकता।
UninstallOpenError=फ़ाइल "%1" खोली नहीं जा सकी। अनइंस्टॉल नहीं किया जा सकता
UninstallUnsupportedVer=अनइंस्टॉल लॉग फ़ाइल "%1" ऐसे स्वरूप में है जिसे अनइंस्टॉलर का यह संस्करण नहीं पहचानता। अनइंस्टॉल नहीं किया जा सकता
UninstallUnknownEntry=अनइंस्टॉल लॉग में एक अज्ञात प्रविष्टि (%1) मिली
ConfirmUninstall=क्या आप वाकई %1 और उसके सभी घटकों को पूरी तरह से हटाना चाहते हैं?
UninstallOnlyOnWin64=इस इंस्टॉलेशन को केवल 64-बिट Windows पर ही अनइंस्टॉल किया जा सकता है।
OnlyAdminCanUninstall=इस इंस्टॉलेशन को केवल व्यवस्थापकीय विशेषाधिकार वाला उपयोगकर्ता ही अनइंस्टॉल कर सकता है।
UninstallStatusLabel=कृपया प्रतीक्षा करें, %1 को आपके कंप्यूटर से हटाया जा रहा है।
UninstalledAll=%1 को आपके कंप्यूटर से सफलतापूर्वक हटा दिया गया।
UninstalledMost=%1 का अनइंस्टॉल पूर्ण हुआ।%n%nकुछ तत्व हटाए नहीं जा सके। इन्हें मैन्युअल रूप से हटाया जा सकता है।
UninstalledAndNeedsRestart=%1 का अनइंस्टॉलेशन पूर्ण करने के लिए, आपके कंप्यूटर को पुनः प्रारंभ करना होगा।%n%nक्या आप अभी पुनः प्रारंभ करना चाहते हैं?
UninstallDataCorrupted="%1" फ़ाइल दूषित है। अनइंस्टॉल नहीं किया जा सकता

; *** Uninstallation phase messages
ConfirmDeleteSharedFileTitle=साझा फ़ाइल हटाएँ?
ConfirmDeleteSharedFile2=सिस्टम के अनुसार निम्न साझा फ़ाइल अब किसी भी प्रोग्राम द्वारा उपयोग में नहीं है। क्या आप चाहते हैं कि अनइंस्टॉलर इस साझा फ़ाइल को हटा दे?%n%nयदि कोई प्रोग्राम अभी भी इस फ़ाइल का उपयोग कर रहा है और इसे हटा दिया जाता है, तो हो सकता है कि वे प्रोग्राम ठीक से काम न करें। यदि आप सुनिश्चित नहीं हैं, तो "नहीं" चुनें। फ़ाइल को अपने सिस्टम पर छोड़ने से कोई नुकसान नहीं होगा।
SharedFileNameLabel=फ़ाइल नाम:
SharedFileLocationLabel=स्थान:
WizardUninstalling=अनइंस्टॉल स्थिति
StatusUninstalling=%1 अनइंस्टॉल किया जा रहा है...

; *** Shutdown block reasons
ShutdownBlockReasonInstallingApp=%1 इंस्टॉल किया जा रहा है।
ShutdownBlockReasonUninstallingApp=%1 अनइंस्टॉल किया जा रहा है।

; The custom messages below aren't used by Setup itself, but if you make
; use of them in your scripts, you'll want to translate them.

[CustomMessages]

NameAndVersion=%1 संस्करण %2
AdditionalIcons=अतिरिक्त शॉर्टकट:
CreateDesktopIcon=डेस्कटॉप शॉर्टकट बनाएँ (&D)
CreateQuickLaunchIcon=त्वरित लॉन्च शॉर्टकट बनाएँ (&Q)
ProgramOnTheWeb=वेब पर %1
UninstallProgram=%1 अनइंस्टॉल करें
LaunchProgram=%1 लॉन्च करें
AssocFileExtension=%1 को %2 फ़ाइल एक्सटेंशन के साथ संबद्ध करें (&A)
AssocingFileExtension=%1 को %2 फ़ाइल एक्सटेंशन के साथ संबद्ध किया जा रहा है...
AutoStartProgramGroupDescription=स्टार्टअप:
AutoStartProgram=%1 को स्वचालित रूप से प्रारंभ करें
AddonHostProgramNotFound=आपके द्वारा चुने गए फ़ोल्डर में %1 नहीं मिल सका।%n%nक्या आप फिर भी जारी रखना चाहते हैं?
