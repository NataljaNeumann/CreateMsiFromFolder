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

#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <commctrl.h>
#include <shellapi.h>
#include <algorithm>
#include <cstdio>
#include <cwchar>
#include <filesystem>
#include <iterator>
#include <memory>
#include <new>
#include <string>
#include <utility>
#include <vector>
#include "BundleLanguageDialogText.h"

namespace
{
    /// DLL instance used to locate the language catalog and dialog resource.
    HINSTANCE module;

    // Language dialog resource
    constexpr int LanguageDialog = 101;
    // Language combo in resources
    constexpr int LanguageCombo = 1001;
    // Language prompt in resources
    constexpr int LanguagePrompt = 1002;

#ifndef CMF_STANDALONE_MSI
    // WiX invokes the extension through this native callback signature.
    // The arguments are the message ID, input data, output data, and extension context.
    constexpr int ThemeLoaded = 1024;

    // Type for extension entry point for WiX messages
    using BAFunctionsProc = HRESULT(WINAPI*)(int, const void*, void*, void*);

    /// Output filled by BAFunctionsCreate using the WiX 4 binary layout.
    struct CreateResults
    {
        DWORD cbSize;                ///< Structure size in bytes supplied by WiX.
        BAFunctionsProc pfnCallback; ///< Extension entry point for WiX messages.
        void* pvContext;             ///< Extension state passed back to the callback.
    };

    /// Input payload for the WiX ThemeLoaded message.
    struct ThemeLoadedArgs
    {
        DWORD cbSize;    ///< Payload size in bytes, used before accessing the window.
        HWND hwndWindow; ///< Main bundle window created for the loaded theme.
    };

#endif

    /// One selectable language from the catalog packaged with the bundle.
    struct Language
    {
        std::wstring strSelector;    ///< Value passed to -lang, such as 1031 or ln-CD.
        std::wstring strCulture;     ///< Windows locale name used for matching and reading direction.
        std::wstring strDisplayName; ///< Native display name shown in the language picker.
    };

    /// Compares two strings ordinally, ignoring case.
    /// @param strLeft First string to compare.
    /// @param strRight Second string to compare.
    /// @return True when the strings compare equal.
    bool Equal(
        const std::wstring& strLeft,
        const std::wstring& strRight
        )
    {
        return CSTR_EQUAL == CompareStringOrdinal(
            strLeft.c_str(), -1, strRight.c_str(), -1, TRUE);
    }

#ifndef CMF_STANDALONE_MSI
    /// Loads the tab-separated catalog shipped beside the extension DLL.
    /// @return Languages sorted by native display name, or an empty list if no catalog entries are available.
    std::vector<Language> ReadLanguages()
    {
        wchar_t wszPath[32768];
        const DWORD dwPathLength = GetModuleFileNameW(module, wszPath, ARRAYSIZE(wszPath));
        if (!dwPathLength || dwPathLength == ARRAYSIZE(wszPath))
        {
            return {};
        }

        // Burn extracts the catalog and this extension into the same directory.
        const auto pathCatalog = std::filesystem::path(wszPath).parent_path() / L"BundleLanguages.tsv";
        FILE* pStream = nullptr;

        if (0 != _wfopen_s(&pStream, pathCatalog.c_str(), L"rt, ccs=UTF-8"))
        {
            return {};
        }

        std::unique_ptr<FILE, decltype(&fclose)> upFile(pStream, fclose);

        std::vector<Language> vLanguages;
        wchar_t wszLineBuffer[256];

        while (fgetws(wszLineBuffer, ARRAYSIZE(wszLineBuffer), upFile.get()))
        {
            std::wstring strLine(wszLineBuffer);
            const auto iLineEnd = strLine.find_first_of(L"\r\n");

            if (iLineEnd != std::wstring::npos)
            {
                strLine.resize(iLineEnd);
            }

            const auto iTab = strLine.find(L'\t');
            if (iTab == std::wstring::npos || iTab == 0 || iTab + 1 == strLine.size())
            {
                continue;
            }

            // Use the culture tag as the display name if Windows has no native name for it.
            Language languageEntry{strLine.substr(0, iTab), strLine.substr(iTab + 1), {}};
            wchar_t wszNativeName[256];
            
            languageEntry.strDisplayName = 
                GetLocaleInfoEx(
                    languageEntry.strCulture.c_str(), 
                    LOCALE_SNATIVEDISPLAYNAME,
                    wszNativeName, 
                    ARRAYSIZE(wszNativeName))
                ? wszNativeName : languageEntry.strCulture;

            vLanguages.push_back(std::move(languageEntry));
        }

        std::stable_sort(vLanguages.begin(), vLanguages.end(), [](const Language& rLeft, const Language& rRight) 
        {
            return CSTR_LESS_THAN == CompareStringEx(
                LOCALE_NAME_USER_DEFAULT, 
                NORM_IGNORECASE, 
                rLeft.strDisplayName.c_str(), -1,
                rRight.strDisplayName.c_str(), -1, 
                nullptr, nullptr, 0);
        });
        return vLanguages;
    }

#endif

    /// Finds an exact locale, a configured alternative, or the sole available variant at a locale level.
    /// @param vLanguages Available bundle languages in display order.
    /// @param strCulture Requested locale. The local copy is shortened while searching its parents.
    /// @return Index of the selected language, or vLanguages.size() if no match was found.
    size_t MatchLanguage(
        const std::vector<Language>& rvLanguages,
        std::wstring strCulture
        )
    {
        // These preferences distinguish scripts and regional defaults when a parent has multiple variants.
        constexpr std::pair<const wchar_t*, const wchar_t*> rgFallbacks[] = {
            {L"no", L"nb-NO"},   {L"fa", L"fa-IR"},      {L"pt", L"pt-PT"},           {L"pt-Latn-BR", L"pt-BR"},
            {L"pa", L"pa-IN"},   {L"pa-Guru", L"pa-IN"}, {L"pa-Arab", L"pa-Arab-PK"}, {L"pa-PK", L"pa-Arab-PK"},
            {L"zh", L"zh-CN"},   {L"zh-Hans", L"zh-CN"}, {L"zh-Hant", L"zh-TW"},      {L"zh-HK", L"zh-TW"},
            {L"zh-MO", L"zh-TW"}};

        while (!strCulture.empty())
        {
            const auto itFallback =
                std::find_if(std::begin(rgFallbacks), std::end(rgFallbacks), [&](const auto& rFallback) 
                {
                    return Equal(rFallback.first, strCulture);
                });

            size_t dwVariant = rvLanguages.size();
            size_t dwFallback = rvLanguages.size();
            size_t dwVariants = 0;
            const std::wstring strPrefix = strCulture + L"-";

            for (size_t dwLanguage = 0; dwLanguage < rvLanguages.size(); ++dwLanguage)
            {
                const auto & rLanguageEntry = rvLanguages[dwLanguage];
                if (Equal(rLanguageEntry.strCulture, strCulture))
                {
                    return dwLanguage;
                }

                if (itFallback != std::end(rgFallbacks) && Equal(rLanguageEntry.strCulture, itFallback->second))
                {
                    dwFallback = dwLanguage;
                }
                if (Equal(rLanguageEntry.strCulture.substr(0, strPrefix.size()), strPrefix))
                {
                    dwVariant = dwLanguage;
                    ++dwVariants;
                }
            }

            if (dwFallback != rvLanguages.size())
            {
                return dwFallback;
            }

            if (dwVariants == 1)
            {
                return dwVariant;
            }

            // Follow Windows' parent first so the search can retain a script such as pa-Arab.
            wchar_t wszParentCulture[LOCALE_NAME_MAX_LENGTH]{};
            if (GetLocaleInfoEx(
                    strCulture.c_str(), 
                    LOCALE_SPARENT, 
                    wszParentCulture, 
                    ARRAYSIZE(wszParentCulture)) &&
                wszParentCulture[0] && 
                !Equal(strCulture, wszParentCulture))
            {
                strCulture = wszParentCulture;
                continue;
            }

            // If Windows provides no parent, remove the last subtag to try a broader locale.
            const auto dwSeparator = strCulture.rfind(L'-');
            if (dwSeparator == std::wstring::npos)
            {
                break;
            }
            strCulture.resize(dwSeparator);
        }
        return rvLanguages.size();
    }

    /// Chooses the initial language from the Windows UI locale.
    /// @param vLanguages Nonempty catalog in picker order.
    /// @return Index of the closest supported language, English, or the first entry if English is absent.
    size_t PreferredLanguage(
        const std::vector<Language>& rvLanguages
        )
    {
        wchar_t wszLocaleName[LOCALE_NAME_MAX_LENGTH]{};

        LCIDToLocaleName(
            MAKELCID(GetUserDefaultUILanguage(), SORT_DEFAULT), 
            wszLocaleName, ARRAYSIZE(wszLocaleName), 0);

        std::wstring strUiCulture(wszLocaleName);

        // Prefer the first named UI language when Windows supplies the preferred-language list.
        ULONG ulLanguageCount = 0;
        ULONG cchPreferredLanguages = 0;

        if (GetUserPreferredUILanguages(
                MUI_LANGUAGE_NAME, 
                &ulLanguageCount, 
                nullptr, 
                &cchPreferredLanguages) &&
            cchPreferredLanguages > 1)
        {
            std::vector<wchar_t> rwchPreferredLanguages(cchPreferredLanguages);
            if (GetUserPreferredUILanguages(
                    MUI_LANGUAGE_NAME, 
                    &ulLanguageCount, 
                    rwchPreferredLanguages.data(),
                    &cchPreferredLanguages) &&
                ulLanguageCount)
            {
                strUiCulture = rwchPreferredLanguages.data();
            }
        }

        const size_t dwPreferred = MatchLanguage(rvLanguages, strUiCulture);
        if (dwPreferred != rvLanguages.size())
        {
            return dwPreferred;
        }

        const auto itEnglish = std::find_if(rvLanguages.begin(), rvLanguages.end(), [](const Language& rLanguage) 
        {
            return Equal(rLanguage.strCulture, L"en-US");
        });

        if (itEnglish == rvLanguages.end())
        {
            return 0;
        } else
        {
            return itEnglish - rvLanguages.begin();
        }
    }

#ifndef CMF_STANDALONE_MSI
    /// Recognizes a command-line switch with either Windows prefix.
    /// @param strArgument Complete argument, including its initial '-' or '/'.
    /// @param pwszName Switch name to compare, without the prefix.
    /// @return True if the full argument matches the named switch.
    bool IsSwitch(
        const std::wstring& strArgument,
        const wchar_t* pwszName
        )
    {
        if (strArgument.empty())
        {
            return false;
        }

        const wchar_t chPrefix = strArgument.front();

        return (chPrefix == L'-' || chPrefix == L'/') 
                && Equal(strArgument.substr(1), pwszName);
    }

#endif

    /// Subclass procedure that draws a static label in right-to-left reading order.
    /// @param hwndWindow Label window receiving the message.
    /// @param uMessage Win32 message identifier.
    /// @param wParam First message argument, forwarded for default processing.
    /// @param lParam Second message argument, forwarded for default processing.
    /// @param uIdSubclass ID used to unregister this subclass when the label is destroyed.
    /// @param dwRefData Optional data supplied when registering the subclass. This handler uses no data.
    /// @return Zero for a handled paint, or the result of the next subclass procedure.
    LRESULT CALLBACK PaintRightToLeftLabel(
        HWND hwndWindow, UINT uMessage, WPARAM wParam, LPARAM lParam,
        UINT_PTR uIdSubclass, [[maybe_unused]] DWORD_PTR dwRefData)
    {
        if (uMessage == WM_NCDESTROY)
        {
            RemoveWindowSubclass(hwndWindow, PaintRightToLeftLabel, uIdSubclass);
        }

        if (uMessage != WM_PAINT)
        {
            return DefSubclassProc(hwndWindow, uMessage, wParam, lParam);
        }

        const int cchLabel = GetWindowTextLengthW(hwndWindow) + 1;
        std::unique_ptr<wchar_t[]> upwszLabel(new (std::nothrow) wchar_t[cchLabel]);
      
        if (!upwszLabel)
        {
            return DefSubclassProc(hwndWindow, uMessage, wParam, lParam);
        }
        const int cchLabelLength = GetWindowTextW(hwndWindow, upwszLabel.get(), cchLabel);

        // Ask the parent for the background brush and draw with the label's current font.
        PAINTSTRUCT psLabel{};
        HDC hdcLabel = BeginPaint(hwndWindow, &psLabel);
        RECT rcBounds{};
        GetClientRect(hwndWindow, &rcBounds);

        auto hbrBackground =
         reinterpret_cast<HBRUSH>(SendMessageW(GetParent(hwndWindow), 
                                               WM_CTLCOLORSTATIC,
                                               reinterpret_cast<WPARAM>(hdcLabel),
                                               reinterpret_cast<LPARAM>(hwndWindow)));
        if (hbrBackground)
        {
            FillRect(hdcLabel, &rcBounds, hbrBackground);
        }

        auto hFontLabel = reinterpret_cast<HFONT>(SendMessageW(hwndWindow, WM_GETFONT, 0, 0));

        HGDIOBJ hobjPreviousFont = hFontLabel ? SelectObject(hdcLabel, hFontLabel) : nullptr;
        UINT uDrawFlags = DT_RIGHT | DT_WORDBREAK | DT_RTLREADING;

        if (GetWindowLongW(hwndWindow, GWL_STYLE) & SS_NOPREFIX)
        {
            uDrawFlags |= DT_NOPREFIX;
        }

        DrawTextW(hdcLabel, upwszLabel.get(), cchLabelLength, &rcBounds, uDrawFlags);

        if (hobjPreviousFont)
        {
            SelectObject(hdcLabel, hobjPreviousFont);
        }

        EndPaint(hwndWindow, &psLabel);
        return 0;
    }

#ifndef CMF_STANDALONE_MSI
    /// Applies right-to-left reading to buttons and text labels in the bundle window.
    /// @param hwndWindow Child window supplied by EnumChildWindows.
    /// @param lParam Caller data from EnumChildWindows. This enumeration uses no caller data.
    /// @return TRUE so enumeration continues with the remaining child windows.
    BOOL CALLBACK ApplyRightToLeft(HWND hwndWindow, [[maybe_unused]] LPARAM lParam)
    {
        wchar_t wszClassName[32]{};
        GetClassNameW(hwndWindow, wszClassName, ARRAYSIZE(wszClassName));

        const bool bStaticText =
            wcscmp(wszClassName, L"Static") == 0 && (GetWindowLongW(hwndWindow, GWL_STYLE) & SS_TYPEMASK) <= SS_RIGHT;

        if (bStaticText || wcscmp(wszClassName, L"Button") == 0)
        {
            SetWindowLongW(hwndWindow, GWL_EXSTYLE, GetWindowLongW(hwndWindow, GWL_EXSTYLE) | WS_EX_RTLREADING);
            if (bStaticText)
            {
                SetWindowSubclass(hwndWindow, PaintRightToLeftLabel, 1, 0);
            }
            InvalidateRect(hwndWindow, nullptr, TRUE);
        }

        return TRUE;
    }

#endif

    /// Looks up the reading direction reported by Windows.
    /// @param strCulture Locale whose reading direction is needed.
    /// @return True for right-to-left reading. A failed lookup yields false.
    bool IsRightToLeft(const std::wstring& strCulture)
    {
        DWORD dwReadingLayout = 0;
        return GetLocaleInfoEx(strCulture.c_str(), 
                               LOCALE_IREADINGLAYOUT | LOCALE_RETURN_NUMBER,
                               reinterpret_cast<wchar_t*>(&dwReadingLayout),
                               sizeof(dwReadingLayout) / sizeof(wchar_t)) &&
               dwReadingLayout == 1;
    }

    /// Shared state for one modal session of the language picker.
    struct Picker
    {
        const std::vector<Language>& rvLanguages; ///< Catalog borrowed from OnThemeLoaded for the modal call.
        size_t iSelected;                         ///< Index to select when the dialog opens.
        HFONT hfontLarger = nullptr;              ///< Font created for the prompt and list, released after the dialog closes.
    };

    /// Updates the picker labels, reading direction, and button widths after a language change.
    /// @param hwndDialog Language picker window.
    /// @param rLanguage Catalog entry selected in the picker.
    void SetDialogText(HWND hwndDialog, const Language& rLanguage)
    {
        const auto* pTranslation =
            std::find_if(std::begin(LanguageDialogTranslations), std::end(LanguageDialogTranslations),
                         [&](const LanguageDialogText& rText) {
                             return CompareStringOrdinal(rLanguage.strCulture.c_str(), -1, rText.pwszCulture, -1,
                                                         TRUE) == CSTR_EQUAL;
                         });

        if (pTranslation == std::end(LanguageDialogTranslations))
        {
            pTranslation = std::find_if(std::begin(LanguageDialogTranslations), std::end(LanguageDialogTranslations),
                                        [](const LanguageDialogText& rText) {
                                            return wcscmp(rText.pwszCulture, L"en-US") == 0;
                                        });
        }

        // Apply the new direction before redrawing the translated prompt.
        const bool bRightToLeft = IsRightToLeft(rLanguage.strCulture);
        const HWND hwndPrompt = GetDlgItem(hwndDialog, LanguagePrompt);
        const LONG lPromptStyle = GetWindowLongW(hwndPrompt, GWL_STYLE) & ~SS_TYPEMASK;

        SetWindowLongW(hwndPrompt, GWL_STYLE, lPromptStyle | (bRightToLeft ? SS_RIGHT : SS_LEFT));
        SetWindowLongW(hwndPrompt, GWL_EXSTYLE,
                       (GetWindowLongW(hwndPrompt, GWL_EXSTYLE) & ~WS_EX_RTLREADING) |
                           (bRightToLeft ? WS_EX_RTLREADING : 0));

        if (bRightToLeft)
        {
            SetWindowSubclass(hwndPrompt, PaintRightToLeftLabel, 1, 0);
        }
        else
        {
            RemoveWindowSubclass(hwndPrompt, PaintRightToLeftLabel, 1);            
        }

        InvalidateRect(hwndPrompt, nullptr, TRUE);

        wchar_t wszTitle[128]{};
        swprintf_s(wszTitle, ARRAYSIZE(wszTitle), L"CreateMsiFromFolder - %ls", pTranslation->pwszTitle);

        SetWindowTextW(hwndDialog, wszTitle);

        SetDlgItemTextW(hwndDialog, LanguagePrompt, pTranslation->pwszPrompt);
        SetDlgItemTextW(hwndDialog, IDOK, pTranslation->pwszContinueButton);
        SetDlgItemTextW(hwndDialog, IDCANCEL, pTranslation->pwszCancelButton);

        // Convert layout values to pixels, then measure each caption and place the buttons from right to left.
        RECT rcSpacing{0, 0, 6, 0};
        RECT rcMinimum{0, 0, 54, 0};

        MapDialogRect(hwndDialog, &rcSpacing);
        MapDialogRect(hwndDialog, &rcMinimum);

        RECT rcBounds{};

        GetWindowRect(GetDlgItem(hwndDialog, IDCANCEL), &rcBounds);

        MapWindowPoints(nullptr, hwndDialog, reinterpret_cast<POINT*>(&rcBounds), 2);

        LONG lRight = rcBounds.right;

        for (int nButtonId : {IDCANCEL, IDOK})
        {
            HWND hwndButton = GetDlgItem(hwndDialog, nButtonId);

            const wchar_t* pwszButtonText =
                nButtonId == IDCANCEL ? pTranslation->pwszCancelButton : pTranslation->pwszContinueButton;

            LONG lWidth = rcMinimum.right;
            HDC hdcButton = GetDC(hwndButton);
            if (hdcButton)
            {
                auto hfontButton = reinterpret_cast<HFONT>(SendMessageW(hwndButton, WM_GETFONT, 0, 0));
                HGDIOBJ hobjPreviousFont = hfontButton ? SelectObject(hdcButton, hfontButton) : nullptr;
                RECT rcTextBounds{};

                DrawTextW(hdcButton, pwszButtonText, -1, &rcTextBounds, DT_CALCRECT | DT_SINGLELINE | DT_NOPREFIX);

                lWidth = std::max(lWidth, rcTextBounds.right + 2 * rcSpacing.right);
                if (hobjPreviousFont)
                {
                    SelectObject(hdcButton, hobjPreviousFont);
                }
                ReleaseDC(hwndButton, hdcButton);
            }

            SetWindowPos(hwndButton, nullptr, lRight - lWidth, 
                        rcBounds.top, lWidth, rcBounds.bottom - rcBounds.top,
                         SWP_NOZORDER | SWP_NOACTIVATE);

            lRight -= lWidth + rcSpacing.right;
        }
    }

    /// Processes initialization, language changes, and dismissal of the modal picker.
    /// @param hwndDialog Dialog window created from the language picker resource.
    /// @param uMessage Win32 dialog message.
    /// @param wParam Message-specific data such as the control ID and notification code.
    /// @param lParam Message-specific data. For WM_INITDIALOG it points to the Picker state.
    /// @return TRUE for a handled message. For WM_INITDIALOG, FALSE preserves the focus set explicitly here.
    INT_PTR CALLBACK PickLanguage(HWND hwndDialog, UINT uMessage, WPARAM wParam, LPARAM lParam)
    {
        HWND hwndCombo = GetDlgItem(hwndDialog, LanguageCombo);
        switch (uMessage)
        {
            case WM_INITDIALOG:
            {
                auto& rPicker = *reinterpret_cast<Picker*>(lParam);

                // Keep the modal state available for subsequent selection notifications.
                SetWindowLongPtrW(hwndDialog, DWLP_USER, lParam);
                auto hfontDialog = reinterpret_cast<HFONT>(SendMessageW(hwndDialog, WM_GETFONT, 0, 0));

                // Enlarge the prompt and language list using the dialog font as the base.
                LOGFONTW lfDescription{};
                if (hfontDialog && GetObjectW(hfontDialog, sizeof(lfDescription), &lfDescription))
                {
                    lfDescription.lfHeight = MulDiv(lfDescription.lfHeight, 13, 11);
                    rPicker.hfontLarger = CreateFontIndirectW(&lfDescription);

                    if (rPicker.hfontLarger)
                    {
                        const auto wParamFont = reinterpret_cast<WPARAM>(rPicker.hfontLarger);

                        SendDlgItemMessageW(hwndDialog, LanguagePrompt, WM_SETFONT, wParamFont, TRUE);
                        SendMessageW(hwndCombo, WM_SETFONT, wParamFont, TRUE);
                    }
                }

                for (const auto& rLanguage : rPicker.rvLanguages)
                {
                    if (0 > SendMessageW(hwndCombo, CB_ADDSTRING, 0,
                        reinterpret_cast<LPARAM>(rLanguage.strDisplayName.c_str())))
                    {
                        EndDialog(hwndDialog, -1);
                        return TRUE;
                    }
                }

                SendMessageW(hwndCombo, CB_SETCURSEL, rPicker.iSelected, 0);
                SetDialogText(hwndDialog, rPicker.rvLanguages[rPicker.iSelected]);

                SetFocus(hwndCombo);

                return FALSE;
            }

            case WM_COMMAND:
            {
                const WORD wControlId = LOWORD(wParam);
                const WORD wNotification = HIWORD(wParam);
                const bool bLanguageChanged = (wNotification == CBN_SELCHANGE || wNotification == CBN_CLOSEUP);

                if (wControlId == LanguageCombo && bLanguageChanged)
                {
                    const auto* pPicker = reinterpret_cast<const Picker*>(GetWindowLongPtrW(hwndDialog, DWLP_USER));
                    const LRESULT lrSelection = SendMessageW(hwndCombo, CB_GETCURSEL, 0, 0);
                    if (pPicker && lrSelection != CB_ERR)
                    {
                        SetDialogText(hwndDialog, pPicker->rvLanguages[lrSelection]);
                    }
                    return TRUE;
                }

                if (wControlId == IDOK)
                {
                    const LRESULT lrSelection = SendMessageW(hwndCombo, CB_GETCURSEL, 0, 0);
                    if (lrSelection != CB_ERR)
                    {
                        EndDialog(hwndDialog, lrSelection + 1); // Reserve zero for cancellation.
                    }
                    return TRUE;
                }

                if (wControlId == IDCANCEL)
                {
                    EndDialog(hwndDialog, 0);
                    return TRUE;
                }
                
                break;
            }
        }

        return FALSE;
    }

#ifndef CMF_STANDALONE_MSI
    /// Starts a new bundle process with the chosen language explicitly set.
    /// @param strSource Absolute path to the original bundle executable.
    /// @param strSelector Language selector from the packaged catalog.
    /// @return True if Windows created the new process.
    bool LaunchBundle(const std::wstring& strSource, const std::wstring& strSelector)
    {
        std::wstring strCommand = L"\"" + strSource + L"\" -lang \"" + strSelector + L"\"";

        // A named selector also identifies the MSI transform when locales share a numeric Windows ID.
        if (strSelector.find_first_not_of(L"0123456789") != std::wstring::npos)
        {
            strCommand += L" CmfMsiTransformSelector=\"" + strSelector + L"\"";
        }

        STARTUPINFOW siStartup{};
        siStartup.cb = sizeof(siStartup);

        PROCESS_INFORMATION piProcess{};
        if (!CreateProcessW(strSource.c_str(), 
                            strCommand.data(), 
                            nullptr, nullptr, 
                            FALSE, 0, 
                            nullptr, nullptr,
                            &siStartup, &piProcess))
        {
            return false;
        }

        CloseHandle(piProcess.hThread);
        CloseHandle(piProcess.hProcess);

        return true;
    }

    /// Applies reading direction and opens the picker for an interactive install.
    /// @param hwndWindow Main window of the active bundle process.
    void OnThemeLoaded(HWND hwndWindow)
    {
        const auto rvLanguages = ReadLanguages();
        if (rvLanguages.empty())
        {
            return;
        }

        int nArgs = 0;

        std::unique_ptr<wchar_t*, decltype(&LocalFree)> upArgs(
            CommandLineToArgvW(GetCommandLineW(), &nArgs),
            LocalFree);

        if (!upArgs)
        {
            return;
        }

        const size_t dwPreferred = PreferredLanguage(rvLanguages);
        size_t iSelected = dwPreferred;
        bool bInteractive = true;
        std::wstring strSource;

        const std::wstring strCleanRoomPrefix = L"-burn.clean.room=";
        const std::wstring strFileHandlePrefix = L"-burn.filehandle.";

        // Burn's clean-room argument identifies the original executable for the localized relaunch.
        // Explicit command-line options bypass the picker. An explicit -lang still sets reading direction.
        for (int iArg = 1; iArg < nArgs; ++iArg)
        {
            const std::wstring strArgument = upArgs.get()[iArg];

            if (strSource.empty() && Equal(strArgument.substr(0, strCleanRoomPrefix.size()), strCleanRoomPrefix))
            {
                strSource = strArgument.substr(strCleanRoomPrefix.size());
                continue;
            }

            if (Equal(strArgument.substr(0, strFileHandlePrefix.size()), strFileHandlePrefix) ||
                IsSwitch(strArgument, L"install"))
            {
                continue;
            }

            bInteractive = false;

            if (!IsSwitch(strArgument, L"lang") || iArg + 1 >= nArgs)
            {
                continue;
            }

            const wchar_t* pwszSelector = upArgs.get()[++iArg];

            const auto itMatch = std::find_if(rvLanguages.begin(), rvLanguages.end(), [&](const Language& rLanguage) {
                return Equal(rLanguage.strSelector, pwszSelector);
            });

            if (itMatch != rvLanguages.end())
            {
                iSelected = itMatch - rvLanguages.begin();
            }
        }

        if (IsRightToLeft(rvLanguages[iSelected].strCulture))
        {
            EnumChildWindows(hwndWindow, ApplyRightToLeft, 0);
        }

        if (!bInteractive)
        {
            return;
        }

        const std::filesystem::path pathSource(strSource);
        if (!pathSource.is_absolute() || 
            !std::filesystem::is_regular_file(pathSource))
        {
            return;
        }

        // Hide the initial theme while the modal picker is active.
        Picker pickerState{rvLanguages, dwPreferred};
        const bool bWasVisible = IsWindowVisible(hwndWindow);
        ShowWindow(hwndWindow, SW_HIDE);

        const INT_PTR nChoice = DialogBoxParamW(module, 
            MAKEINTRESOURCEW(LanguageDialog), 
            hwndWindow, PickLanguage,
            reinterpret_cast<LPARAM>(&pickerState));

        if (pickerState.hfontLarger)
        {
            DeleteObject(pickerState.hfontLarger);
        }

        // Close this instance after cancellation or a successful relaunch. Restore the theme if relaunch fails.
        const bool bCancelled = nChoice == 0;
        const bool bRelaunched = nChoice > 0 && LaunchBundle(strSource, rvLanguages[nChoice - 1].strSelector);

        if (bCancelled || bRelaunched)
        {
            PostQuitMessage(0);
        }
        else if (bWasVisible)
        {
            ShowWindow(hwndWindow, SW_SHOW);
        }
    }

    /// Receives WiX extension messages and initializes the UI when the theme is ready.
    /// @param nMessage WiX BAFunctions message ID.
    /// @param pvArgs Input payload. ThemeLoaded supplies a ThemeLoadedArgs block.
    /// @param pvResults Optional output payload. ThemeLoaded requires no output.
    /// @param pvContext Extension state supplied by WiX. This extension has no per-callback state.
    /// @return S_OK for an accepted ThemeLoaded message, E_INVALIDARG for invalid input, or E_NOTIMPL for other messages.
    HRESULT WINAPI Dispatch(
        int nMessage, 
        const void* pvArgs, 
        [[maybe_unused]] void* pvResults,                    
        [[maybe_unused]] void* pvContext)
    {
        if (nMessage != ThemeLoaded)
        {
            return E_NOTIMPL;
        }

        const auto* pTheme = static_cast<const ThemeLoadedArgs*>(pvArgs);        
        if (!pTheme || pTheme->cbSize < sizeof(ThemeLoadedArgs))
        {
            return E_INVALIDARG;
        }

        // Contain C++ exceptions at the native callback boundary.
        try
        {
            OnThemeLoaded(pTheme->hwndWindow);
        }
        catch (...)
        {
            OutputDebugStringW(L"Bundle language UI could not be initialized.\n");
        }

        return S_OK;
    }
}

/// Records the module instance when Windows loads the extension.
/// @param hInstance Handle to this DLL.
/// @param dwReason Loader notification code.
/// @param pvReserved System-supplied data for the notification. This DLL does not use it.
/// @return TRUE to allow loading to continue.
BOOL WINAPI DllMain(
    HINSTANCE hInstance, 
    DWORD dwReason, 
    [[maybe_unused]] LPVOID pvReserved
    )
{
    if (dwReason == DLL_PROCESS_ATTACH)
    {
        module = hInstance;
    }

    return TRUE;
}

/// Registers the extension callback with the WiX bootstrapper application.
/// @param pvArgs Input payload from WiX. Registration requires no input fields.
/// @param pResults Output structure supplied by WiX for the callback and its context.
/// @return S_OK after registration, or E_INVALIDARG if the output structure is absent or has the wrong size.
extern "C" HRESULT WINAPI BAFunctionsCreate(
    [[maybe_unused]] const void* pvArgs, 
    CreateResults* pResults
    )
{
    if (!pResults || pResults->cbSize != sizeof(CreateResults))
    {
        return E_INVALIDARG;
    }

    pResults->pfnCallback = Dispatch;
    pResults->pvContext = nullptr;

    return S_OK;
}
#else
}

#include "MsiLauncher.inl"
#endif
