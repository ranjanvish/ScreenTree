#pragma once
#include <string>
#include <algorithm>
#include <cwctype>
#include <cwchar>

namespace st {
// Chromium AUMIDs can carry a user-data directory and a profile suffix.
// Collapse them before applying privacy rules or saving background playback.
inline std::wstring mediaId(std::wstring id){
    id.erase(0,id.find_last_of(L"\\/")+1);
    std::transform(id.begin(),id.end(),id.begin(),std::towlower);
    auto family=[&](const wchar_t* root){
        auto n=std::wcslen(root);
        return id.compare(0,n,root)==0&&(id.size()==n||id[n]==L'.');
    };
    if(family(L"chrome")||family(L"google.chrome"))return L"chrome.exe";
    if(family(L"brave")||family(L"bravesoftware.brave"))return L"brave.exe";
    if(family(L"msedge")||family(L"microsoft.edge")||family(L"microsoft.microsoftedge")||
       family(L"edge")||id.rfind(L"microsoft.microsoftedge_8wekyb3d8bbwe!",0)==0)
        return L"msedge.exe";
    return id;
}
}
