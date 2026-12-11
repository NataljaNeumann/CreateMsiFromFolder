#pragma once

/*
Copyright(c) 2026 NataljaNeumann@gmx.de

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files(the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and /or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions :

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/

/// Translated captions displayed while a language is selected in the picker.
struct LanguageDialogText
{
    const wchar_t* pwszCulture;                  ///< Locale tag matching an entry in the bundle catalog.
    const wchar_t* pwszTitle;                    ///< Localized suffix appended to the product name in the window title.
    const wchar_t* pwszPrompt;                   ///< Instruction above the language list.
    const wchar_t* pwszContinueButton;           ///< Caption that confirms the selected language.
    const wchar_t* pwszCancelButton;             ///< Caption that cancels setup from the picker.
};

/// Lookup table used for immediate caption changes. The en-US entry supplies missing translations.
inline constexpr LanguageDialogText LanguageDialogTranslations[] =
{
    { L"ha-Latn-NG",    L"Harshen girkawa",         L"Zaɓi harshen girkawa.",                           L"Ci gaba",        L"Soke" },
    { L"ln-CD",         L"Lokóta ya botyi",         L"Poná lokóta ya botyi.",                           L"Koba",           L"Tika" },
    { L"ug-CN",         L"ئورنىتىش تىلى",          L"ئورنىتىش تىلىنى تاللاڭ.",                           L"داۋاملاشتۇرۇش",   L"بىكار قىلىش" },
    { L"af-ZA",         L"Installasietaal",         L"Kies die taal vir installasie.",                  L"Gaan voort",     L"Kanselleer" },
    { L"am-ET",         L"የመጫኛ ቋንቋ",              L"የመጫኛ ቋንቋ ይምረጡ።",                               L"ቀጥል",           L"ሰርዝ" },
    { L"ar-SA",         L"لغة التثبيت",            L"اختر لغة التثبيت.",                                L"متابعة",         L"إلغاء" },
    { L"as-IN",         L"ইনষ্টলেশ্যনৰ ভাষা",          L"ইনষ্টলেশ্যনৰ ভাষা বাছনি কৰক।",                        L"আগবাঢ়ক",        L"বাতিল কৰক" },
    { L"az-Latn-AZ",    L"Quraşdırma dili",         L"Quraşdırma dilini seçin.",                        L"Davam et",       L"Ləğv et" },
    { L"be-BY",         L"Мова ўсталявання",        L"Выберыце мову ўсталявання.",                      L"Працягнуць",     L"Скасаваць" },
    { L"bg-BG",         L"Език на инсталиране",     L"Изберете език за инсталирането.",                 L"Напред",         L"Отказ" },
    { L"bn-BD",         L"ইনস্টলেশনের ভাষা",         L"ইনস্টলেশনের ভাষা নির্বাচন করুন।",                      L"এগিয়ে যান",       L"বাতিল" },
    { L"bo-CN",         L"སྒྲིག་འཇུག་གི་སྐད་ཡིག",               L"སྒྲིག་འཇུག་གི་སྐད་ཡིག་འདེམས་རོགས།",                                   L"མུ་མཐུད།",           L"ཕྱིར་འཐེན།" },
    { L"bs-Latn-BA",    L"Jezik instalacije",       L"Odaberite jezik instalacije.",                    L"Nastavi",        L"Otkaži" },
    { L"ca-ES",         L"Llengua d’instal·lació",  L"Trieu la llengua de la instal·lació.",            L"Continua",       L"Cancel·la" },
    { L"cs-CZ",         L"Jazyk instalace",         L"Vyberte jazyk instalace.",                        L"Pokračovat",     L"Zrušit" },
    { L"da-DK",         L"Installationssprog",      L"Vælg installationssprog.",                        L"Fortsæt",        L"Annuller" },
    { L"de-DE",         L"Installationssprache",    L"Wählen Sie die Sprache für die Installation.",    L"Weiter",         L"Abbrechen" },
    { L"dz-BT",         L"གཞི་བཙུགས་སྐད་ཡིག",                L"གཞི་བཙུགས་ཀྱི་སྐད་ཡིག་གདམ་ཁ་རྐྱབ།",                                  L"འཕྲོ་མཐུད།",           L"ཆ་མེད་གཏང་།" },
    { L"el-GR",         L"Γλώσσα εγκατάστασης",     L"Επιλέξτε τη γλώσσα εγκατάστασης.",                L"Συνέχεια",       L"Ακύρωση" },
    { L"en-US",         L"Setup language",          L"Choose the language for setup.",                  L"Continue",       L"Cancel" },
    { L"eo",            L"Instala lingvo",          L"Elektu la lingvon por la instalado.",             L"Daŭrigi",        L"Nuligi" },
    { L"es-ES",         L"Idioma de instalación",   L"Elija el idioma de la instalación.",              L"Continuar",      L"Cancelar" },
    { L"et-EE",         L"Paigalduskeel",           L"Valige paigalduse keel.",                         L"Jätka",          L"Loobu" },
    { L"fa-AF",         L"زبان نصب",                L"زبان نصب را انتخاب کنید.",                        L"ادامه",          L"لغو" },
    { L"fa-IR",         L"زبان نصب",                L"زبان نصب را انتخاب کنید.",                        L"ادامه",          L"انصراف" },
    { L"fi-FI",         L"Asennuskieli",            L"Valitse asennuksen kieli.",                       L"Jatka",          L"Peruuta" },
    { L"fil-PH",        L"Wika ng pag-install",     L"Piliin ang wika para sa pag-install.",            L"Magpatuloy",     L"Kanselahin" },
    { L"fr-FR",         L"Langue d'installation",   L"Choisissez la langue de l'installation.",         L"Continuer",      L"Annuler" },
    { L"ga-IE",         L"Teanga na suiteála",      L"Roghnaigh teanga na suiteála.",                   L"Lean ar aghaidh", L"Cealaigh" },
    { L"he-IL",         L"שפת ההתקנה",             L"בחר את שפת ההתקנה.",                               L"המשך",           L"ביטול" },
    { L"hi-IN",         L"स्थापना की भाषा",            L"स्थापना के लिए भाषा चुनें।",                             L"जारी रखें",         L"रद्द करें" },
    { L"hr-HR",         L"Jezik instalacije",       L"Odaberite jezik instalacije.",                    L"Nastavi",        L"Odustani" },
    { L"hu-HU",         L"A telepítés nyelve",      L"Válassza ki a telepítés nyelvét.",                L"Tovább",         L"Mégse" },
    { L"hy-AM",         L"Տեղադրման լեզու",         L"Ընտրեք տեղադրման լեզուն։",                         L"Շարունակել",     L"Չեղարկել" },
    { L"id-ID",         L"Bahasa penginstalan",     L"Pilih bahasa untuk penginstalan.",                L"Lanjutkan",      L"Batal" },
    { L"ig-NG",         L"Asụsụ nrụnye",            L"Họrọ asụsụ maka nrụnye.",                         L"Gaa n'ihu",      L"Kagbuo" },
    { L"is-IS",         L"Tungumál uppsetningar",   L"Veldu tungumál uppsetningar.",                    L"Halda áfram",    L"Hætta við" },
    { L"it-IT",         L"Lingua di installazione", L"Scegli la lingua per l'installazione.",           L"Continua",       L"Annulla" },
    { L"ja-JP",         L"セットアップの言語",        L"セットアップで使用する言語を選んでください。",           L"続行",           L"キャンセル" },
    { L"ka-GE",         L"ინსტალაციის ენა",         L"აირჩიეთ ინსტალაციის ენა.",                          L"გაგრძელება",     L"გაუქმება" },
    { L"kk-KZ",         L"Орнату тілі",             L"Орнату тілін таңдаңыз.",                          L"Жалғастыру",     L"Бас тарту" },
    { L"km-KH",         L"ភាសាដំឡើង",               L"ជ្រើសរើសភាសាសម្រាប់ការដំឡើង។",                       L"បន្ត",            L"បោះបង់" },
    { L"kn-IN",         L"ಸ್ಥಾಪನೆಯ ಭಾಷೆ",          L"ಸ್ಥಾಪನೆಗಾಗಿ ಭಾಷೆಯನ್ನು ಆಯ್ಕೆಮಾಡಿ.",                  L"ಮುಂದುವರಿಸಿ",     L"ರದ್ದುಮಾಡಿ" },
    { L"ko-KR",         L"설치 언어",                L"설치에 사용할 언어를 선택하세요.",                    L"계속",            L"취소" },
    { L"ku-Arab-IQ",    L"زمانی دامەزراندن",       L"زمانی دامەزراندن هەڵبژێرە.",                       L"بەردەوام بە",    L"هەڵوەشاندنەوە" },
    { L"ky-KG",         L"Орнотуу тили",            L"Орнотуу тилин тандаңыз.",                         L"Улантуу",        L"Жокко чыгаруу" },
    { L"la",            L"Lingua institutionis",    L"Linguam institutionis elige.",                    L"Perge",          L"Rescinde" },
    { L"lo-LA",         L"ພາສາການຕິດຕັ້ງ",            L"ເລືອກພາສາສຳລັບການຕິດຕັ້ງ.",                            L"ສືບຕໍ່",            L"ຍົກເລີກ" },
    { L"lt-LT",         L"Diegimo kalba",           L"Pasirinkite diegimo kalbą.",                      L"Tęsti",          L"Atšaukti" },
    { L"lv-LV",         L"Instalēšanas valoda",     L"Izvēlieties instalēšanas valodu.",                L"Turpināt",       L"Atcelt" },
    { L"mi-NZ",         L"Reo tāutanga",            L"Kōwhiria te reo mō te tāutanga.",                 L"Haere tonu",     L"Whakakore" },
    { L"mk-MK",         L"Јазик на инсталацијата",  L"Изберете јазик за инсталацијата.",                L"Продолжи",       L"Откажи" },
    { L"ml-IN",         L"ഇൻസ്റ്റലേഷൻ ഭാഷ",     L"ഇൻസ്റ്റലേഷനുള്ള ഭാഷ തിരഞ്ഞെടുക്കുക.",        L"തുടരുക",       L"റദ്ദാക്കുക" },
    { L"mn-MN",         L"Суулгалтын хэл",          L"Суулгалтын хэлийг сонгоно уу.",                   L"Үргэлжлүүлэх",   L"Цуцлах" },
    { L"mr-IN",         L"स्थापनेची भाषा",              L"स्थापनेसाठी भाषा निवडा.",                              L"पुढे जा",          L"रद्द करा" },
    { L"ms-MY",         L"Bahasa pemasangan",       L"Pilih bahasa untuk pemasangan.",                  L"Teruskan",       L"Batal" },
    { L"mt-MT",         L"Lingwa tal-installazzjoni", L"Agħżel il-lingwa għall-installazzjoni.",        L"Kompli",         L"Ikkanċella" },
    { L"my-MM",         L"ထည့်သွင်းမှု ဘာသာစကား",     L"ထည့်သွင်းရန် ဘာသာစကား ရွေးပါ။",                        L"ဆက်လုပ်ရန်",       L"မလုပ်တော့ပါ" },
    { L"nb-NO",         L"Installasjonsspråk",      L"Velg språk for installasjonen.",                  L"Fortsett",       L"Avbryt" },
    { L"ne-NP",         L"स्थापनाको भाषा",             L"स्थापनाका लागि भाषा छान्नुहोस्।",                          L"जारी राख्नुहोस्",     L"रद्द गर्नुहोस्" },
    { L"nl-NL",         L"Installatietaal",         L"Kies de taal voor de installatie.",               L"Doorgaan",       L"Annuleren" },
    { L"or-IN",         L"ସ୍ଥାପନ ଭାଷା",                L"ସ୍ଥାପନ ପାଇଁ ଭାଷା ବାଛନ୍ତୁ।",                              L"ଆଗକୁ ବଢ଼ନ୍ତୁ",       L"ବାତିଲ କରନ୍ତୁ" },
    { L"pa-Arab-PK",    L"انسٹالیشن دی زبان",      L"انسٹالیشن لئی زبان چُݨو۔",                          L"اگے ودھو",       L"ردّ کرو" },
    { L"pa-IN",         L"ਇੰਸਟਾਲੇਸ਼ਨ ਦੀ ਭਾਸ਼ਾ",         L"ਇੰਸਟਾਲੇਸ਼ਨ ਲਈ ਭਾਸ਼ਾ ਚੁਣੋ।",                             L"ਅੱਗੇ ਵਧੋ",         L"ਰੱਦ ਕਰੋ" },
    { L"pl-PL",         L"Język instalacji",        L"Wybierz język instalacji.",                       L"Kontynuuj",      L"Anuluj" },
    { L"ps-AF",         L"د لګولو ژبه",            L"د لګولو لپاره ژبه وټاکئ.",                         L"دوام ورکړئ",     L"لغوه کړئ" },
    { L"pt-BR",         L"Idioma de instalação",    L"Escolha o idioma da instalação.",                 L"Continuar",      L"Cancelar" },
    { L"pt-PT",         L"Idioma de instalação",    L"Escolha o idioma da instalação.",                 L"Continuar",      L"Cancelar" },
    { L"quz-PE",        L"Churay simi",             L"Churanapaq simita akllay.",                       L"Qatiy",          L"Tatiy" },
    { L"ro-RO",         L"Limba de instalare",      L"Alegeți limba pentru instalare.",                 L"Continuă",       L"Anulează" },
    { L"ru-RU",         L"Язык установки",          L"Выберите язык установки.",                        L"Продолжить",     L"Отмена" },
    { L"rw-RW",         L"Ururimi rwo kwinjizamo",  L"Hitamo ururimi rwo kwinjizamo porogaramu.",       L"Komeza",         L"Hagarika" },
    { L"sa-IN",         L"संस्थापनभाषा",               L"संस्थापनाय भाषां वृणीत।",                               L"अग्रे गच्छतु",        L"निरस्यतु" },
    { L"sd-Arab",       L"انسٽاليشن جي ٻولي",      L"انسٽاليشن لاءِ ٻولي چونڊيو.",                        L"جاري رکو",       L"رد ڪريو" },
    { L"sk-SK",         L"Jazyk inštalácie",        L"Vyberte jazyk inštalácie.",                       L"Pokračovať",     L"Zrušiť" },
    { L"sl-SI",         L"Jezik namestitve",        L"Izberite jezik namestitve.",                      L"Nadaljuj",       L"Prekliči" },
    { L"so-SO",         L"Luqadda rakibidda",       L"Dooro luqadda rakibidda.",                        L"Sii wad",        L"Jooji" },
    { L"sq-AL",         L"Gjuha e instalimit",      L"Zgjidhni gjuhën e instalimit.",                   L"Vazhdo",         L"Anulo" },
    { L"sr-Latn-RS",    L"Jezik instalacije",       L"Izaberite jezik instalacije.",                    L"Nastavi",        L"Otkaži" },
    { L"sv-SE",         L"Installationsspråk",      L"Välj språk för installationen.",                  L"Fortsätt",       L"Avbryt" },
    { L"sw-KE",         L"Lugha ya usakinishaji",   L"Chagua lugha ya usakinishaji.",                   L"Endelea",        L"Ghairi" },
    { L"ta-IN",         L"நிறுவல் மொழி",         L"நிறுவலுக்கான மொழியைத் தேர்ந்தெடுக்கவும்.",   L"தொடரவும்",     L"ரத்துசெய்" },
    { L"tg-Cyrl-TJ",    L"Забони насб",             L"Забони насбро интихоб кунед.",                    L"Идома",          L"Бекор кардан" },
    { L"th-TH",         L"ภาษาการติดตั้ง",              L"เลือกภาษาสำหรับการติดตั้ง",                               L"ดำเนินการต่อ",       L"ยกเลิก" },
    { L"ti-ET",         L"ቋንቋ መትከሊ",              L"ቋንቋ መትከሊ ምረጽ።",                                 L"ቀጽል",            L"ሰርዝ" },
    { L"tk-TM",         L"Gurnama dili",            L"Gurnamak üçin dil saýlaň.",                       L"Dowam et",       L"Ýatyr" },
    { L"tr-TR",         L"Kurulum dili",            L"Kurulum dilini seçin.",                           L"Devam et",       L"İptal" },
    { L"uk-UA",         L"Мова встановлення",       L"Виберіть мову встановлення.",                     L"Продовжити",     L"Скасувати" },
    { L"ur-PK",         L"تنصیب کی زبان",          L"تنصیب کے لیے زبان منتخب کریں۔",                    L"جاری رکھیں",     L"منسوخ کریں" },
    { L"uz-Latn-UZ",    L"O‘rnatish tili",          L"O‘rnatish tilini tanlang.",                       L"Davom etish",    L"Bekor qilish" },
    { L"vi-VN",         L"Ngôn ngữ cài đặt",        L"Chọn ngôn ngữ dùng để cài đặt.",                  L"Tiếp tục",       L"Hủy" },
    { L"wo-SN",         L"Làkku samp gi",           L"Tànnal làkk wi ngay jëfandikoo ci samp gi.",      L"Kontine",        L"Neenal" },
    { L"yo-NG",         L"Èdè ìfisórí ẹ̀rọ",         L"Yan èdè fún ìfisórí ẹ̀rọ.",                        L"Tẹ̀ síwájú",      L"Fagilé" },
    { L"zh-CN",         L"安装语言",                 L"请选择安装程序使用的语言。",                          L"继续",            L"取消" },
    { L"zh-TW",         L"安裝語言",                 L"請選擇安裝程式使用的語言。",                          L"繼續",            L"取消" },
};
