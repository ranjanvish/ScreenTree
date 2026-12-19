#include "history.h"
#include <shellapi.h>
#include <shlobj.h>
#include <wtsapi32.h>
#include <set>
#include "media.h"
using namespace st;
namespace {
constexpr UINT TRAY=WM_APP+1,OPEN=WM_APP+2,RELOAD=WM_APP+3,FLUSH=WM_APP+4,MEDIA=WM_APP+5,RESET=WM_APP+6,QUIT=WM_APP+7,PAUSE=WM_APP+8;
constexpr wchar_t CLASS[]=L"ScreenTree.Recorder.1";
HWND wnd=nullptr,fore=nullptr;
UINT taskbar=0;
HWINEVENTHOOK hook=nullptr;
NOTIFYICONDATA tray{sizeof(tray)};
HPOWERNOTIFY power=nullptr;
std::unique_ptr<History> history;
std::unique_ptr<Engine> engine;
Media* media=nullptr;
str folder,base,manual,domain,domainApp;
std::map<str,str> cfg;
std::set<str> alerts;
ms domainAt=0,lastCheck=0,lastTip=0,daily=-1,sinceBreak=0,previousActive=0,prevInput=0;
bool error=false,probe=false,done=false,wts=false;
int goal=0,idle=5,rest=0,eyes=0;
str get(const str& k,const str& def=L""){auto i=cfg.find(k);return i==cfg.end()?def:i->second;}
int number(const str& k,int def){auto i=cfg.find(k);return i==cfg.end()?def:_wtoi(i->second.c_str());}
str lower(str v){std::transform(v.begin(),v.end(),v.begin(),towlower);return v;}
DWORD currentPid=0;
str nameOf(HWND w){
    currentPid=0;
    if(!w||!IsWindow(w))return {};
    DWORD pid=0;GetWindowThreadProcessId(w,&pid);
    if(!pid)return {};
    HANDLE p=OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION,FALSE,pid);
    if(!p)return {};
    wchar_t path[2048]; DWORD len=ARRAYSIZE(path);
    bool success=QueryFullProcessImageName(p,0,path,&len)!=0;
    CloseHandle(p); if(!success)return {};
    str exe(path,len);
    exe=lower(exe.substr(exe.find_last_of(L"\\/")+1));
    currentPid=pid;
    if(exe==L"explorer.exe"){
        wchar_t cls[100]{};GetClassName(w,cls,100);
        if(!wcscmp(cls,L"Progman")||!wcscmp(cls,L"WorkerW")||!wcsncmp(cls,L"Shell_",6))
            return L"windows desktop";
    }
    if(exe==L"applicationframehost.exe"){
        DWORD child=0;
        EnumChildWindows(w,[](HWND c,LPARAM data)->BOOL{
            wchar_t cls[100];GetClassName(c,cls,100);
            if(wcscmp(cls,L"Windows.UI.Core.CoreWindow")==0){GetWindowThreadProcessId(c,(DWORD*)data);return FALSE;}return TRUE;
        },(LPARAM)&child);
        if(child&&pid!=child){
            auto cp=OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION,FALSE,child);
            if(cp){len=ARRAYSIZE(path);if(QueryFullProcessImageName(cp,0,path,&len)){
                str x(path,len);exe=lower(x.substr(x.find_last_of(L"\\/")+1));currentPid=child;
            }CloseHandle(cp);}
        }
    }
    return exe;
}
bool isLocked(){
    LPWSTR data=nullptr;DWORD n=0;
    if(!WTSQuerySessionInformation(WTS_CURRENT_SERVER_HANDLE,WTS_CURRENT_SESSION,WTSSessionInfoEx,&data,&n))return false;
    auto s=(WTSINFOEXW*)data;
    bool val=n>=sizeof(WTSINFOEXW)&&s->Level==1&&s->Data.WTSInfoExLevel1.SessionFlags==WTS_SESSIONSTATE_LOCK;
    WTSFreeMemory(data);return val;
}
void openUI(){
    if(probe)return;
    HWND dashboard=FindWindow(nullptr,L"ScreenTree  •  Digital wellbeing");
    if(dashboard){
        if(IsIconic(dashboard))ShowWindowAsync(dashboard,SW_RESTORE);
        SetForegroundWindow(dashboard);return;
    }
    str file=base+L"ScreenTree.Dashboard.exe",cmd=L"\""+file+L"\"";
    STARTUPINFO si{sizeof(si)};PROCESS_INFORMATION pi{};
    if(CreateProcess(file.c_str(),cmd.data(),nullptr,nullptr,FALSE,0,nullptr,base.c_str(),&si,&pi)){
        CloseHandle(pi.hThread);CloseHandle(pi.hProcess);
    }else MessageBox(nullptr,L"Keep ScreenTree.Dashboard.exe beside ScreenTree.exe, or reinstall ScreenTree.",L"ScreenTree",MB_ICONWARNING);
}
str duration(ms n){return std::to_wstring(n/3600000)+L"h "+std::to_wstring(n/60000%60)+L"m "+std::to_wstring(n/1000%60)+L"s";}
void toast(const str& title,const str& detail){
    if(probe)return;
    tray.uFlags=NIF_INFO;tray.dwInfoFlags=NIIF_INFO;
    wcsncpy_s(tray.szInfoTitle,title.c_str(),_TRUNCATE);wcsncpy_s(tray.szInfo,detail.c_str(),_TRUNCATE);
    Shell_NotifyIcon(NIM_MODIFY,&tray);
}
void icon(bool add=false){
    if(probe)return;
    auto& e=*engine;auto t=e.current();
    str msg=error?L"Storage error • check disk":e.state.paused?L"Paused":L"Today  "+duration(e.totals.active);
    if(!e.state.paused&&!error)msg+=L"\n"+(t.kind==Active?t.app:t.kind==Idle?L"Inactive Time":t.kind==Locked?L"PC Locked":L"ScreenTree");
    tray.hWnd=wnd;tray.uID=1;tray.uCallbackMessage=TRAY;
    tray.uFlags=NIF_ICON|NIF_MESSAGE|NIF_TIP;
    wcsncpy_s(tray.szTip,(L"ScreenTree  •  "+msg).c_str(),_TRUNCATE);
    Shell_NotifyIcon(add?NIM_ADD:NIM_MODIFY,&tray);lastTip=GetTickCount64();
}
void traits(){
    auto& s=engine->state;
    s.hidden=!s.app.empty()&&number(L"hide:"+s.app,0);
    s.media.clear();s.watch=!s.app.empty()&&(manual==s.app||number(L"keep:"+s.app,0));
    s.site=number(L"sites",0)&&domainApp==s.app&&ms(GetTickCount64())-domainAt<45000?domain:L"";
    if(s.paused||s.off||s.locked||s.hidden)return;
    str stem=s.app.substr(0,s.app.rfind(L'.'));
    for(auto& id:media->sources()){
        if(probe)continue;
        if(number(L"hide:"+id,0)||number(L"hide:"+id+L".exe",0))continue;
        bool match=!stem.empty()&&(id==s.app||id==stem||
            (stem==L"spotify"&&id.rfind(L"spotifyab.spotifymusic_",0)==0));
        if(match){s.watch=true;continue;}
        if(s.media.empty())s.media=id;
    }
}
void changeApp(HWND w){
    if(w!=fore){if(manual!=L"@next")manual.clear();if(fore){domainApp.clear();domain.clear();}}
    fore=w;
    auto app=nameOf(w);
    if(manual==L"@next"&&!app.empty()&&app!=L"explorer.exe"&&app!=L"screentree.engine.exe")manual=app;
    if(probe&&!app.empty())app=L"probe.exe";
    engine->state.app=app;
    traits();
}
void configure(){
    history->settings(cfg);
    idle=std::clamp(number(L"idle",5),1,120);
    goal=number(L"goal",0);rest=number(L"break",0);eyes=number(L"eyes",0);
    engine->idleAfter=idle*60000LL;
    engine->state.paused=number(L"pause",0)!=0;
    media->set(number(L"media",1)&&!engine->state.paused);
    if(!number(L"sites",0)||engine->state.paused){domain.clear();domainApp.clear();}
    traits();icon();
}
void toggle(){
    engine->advance(sample(),true);
    history->db.exec(engine->state.paused?"INSERT OR REPLACE INTO settings VALUES('pause','0')":"INSERT OR REPLACE INTO settings VALUES('pause','1')");
    configure();
}
void remind(const str& key,const str& name,const str& body){
    if(alerts.insert(key).second)toast(name,body);
}
void CALLBACK switched(HWINEVENTHOOK,DWORD,HWND,LONG,LONG,DWORD,DWORD);
void tick(){
    auto n=sample();auto& e=*engine;
    e.advance(n);
    if(error){e.flush();error=false;icon();}
    if(!hook||n.tick-lastCheck>=1000){
        lastCheck=n.tick;
        if(!wts&&WTSRegisterSessionNotification(wnd,NOTIFY_FOR_THIS_SESSION)){
            wts=true;e.state.locked=isLocked();
        }
        if(!hook)hook=SetWinEventHook(EVENT_SYSTEM_FOREGROUND,EVENT_SYSTEM_FOREGROUND,nullptr,switched,0,0,WINEVENT_OUTOFCONTEXT);
        HWND w=GetForegroundWindow();
        if(w!=fore||e.state.app.empty()||!IsWindow(fore))changeApp(w);
        if(!domain.empty()&&n.tick-domainAt>=45000){domain.clear();traits();}
    }
    if(n.tick-lastTip>=10000)icon();
    if(e.state.paused||e.sleeping)return;
    auto& t=e.totals;
    if(daily!=t.day){daily=t.day;alerts.clear();sinceBreak=t.active;previousActive=t.active;}
    if(n.lastInput-prevInput>=60000&&prevInput!=0)sinceBreak=t.active;
    prevInput=n.lastInput;
    if(e.current().kind!=Active){previousActive=t.active;return;}
    if(goal>0&&t.active>=goal*60000LL)remind(L"goal",L"Daily goal reached",duration(t.active)+L" of app use today");
    auto period=[&](int mins){return mins>0&&t.active>previousActive&&(t.active-sinceBreak)/(60000LL*mins)>(previousActive-sinceBreak)/(60000LL*mins);};
    if(period(rest))toast(L"Time for a break",L"Stand up and stretch for a moment.");
    else if(period(eyes))toast(L"Rest your eyes",L"Look away from the screen for a moment.");
    previousActive=t.active;
    int bed=number(L"bed",-1);
    if(bed>=0&&n.wall%DAY/60000>=bed)remind(L"bed",L"Wind down",L"You reached your bedtime reminder.");
    auto& app=e.state.app;
    int mins=number(L"limit:"+app,0);
    bool over=mins>0&&t.apps[app]>=mins*60000LL;
    bool focus=number(L"focus:"+app,0)&&_wtoi64(get(L"focusUntil").c_str())>n.wall;
    if(over||focus){
        str key=(focus?L"focus:":L"limit:")+app;
        remind(key,focus?L"Focus mode":L"App limit reached",app+L"  •  "+duration(t.apps[app]));
        if((focus||number(L"block",0))&&fore&&GetForegroundWindow()==fore&&app!=L"explorer.exe"&&app!=L"windows desktop"&&
           app!=L"screentree.dashboard.exe"&&app!=L"taskmgr.exe"&&!IsIconic(fore))ShowWindowAsync(fore,SW_MINIMIZE);
    }
}
void onError(){
    if(error)return;
    error=true;icon();toast(L"ScreenTree could not save",L"Check disk space and permissions. ScreenTree will retry.");
}
void CALLBACK switched(HWINEVENTHOOK,DWORD,HWND w,LONG,LONG,DWORD,DWORD eventTime){
    if(!engine||done||engine->sleeping)return;
    try{
        auto n=sample();auto old=engine->cursor();
        ms lag=DWORD(DWORD(n.tick)-eventTime);
        if(lag>0&&lag<2000&&n.tick-lag>=old.tick){
            n.tick-=lag;n.awake-=lag;n.wall-=lag;if(n.lastInput>n.tick)n.lastInput=old.lastInput;
        }
        engine->advance(n);changeApp(w);
    }catch(...){onError();}
}
void marker(const str& text){
    engine->advance(sample(),true);
    if(!engine->state.paused)history->event(engine->cursor().wall,text);
}
void menu(){
    engine->advance(sample(),true);auto& e=*engine;
    HMENU m=CreatePopupMenu();POINT p;GetCursorPos(&p);
    AppendMenu(m,MF_STRING,1,(L"Today  •  "+duration(e.totals.active)).c_str());
    if(e.current().kind==Active)AppendMenu(m,MF_DISABLED,0,(e.state.app+L"   "+duration(e.totals.apps[e.state.app])).c_str());
    AppendMenu(m,MF_SEPARATOR,0,nullptr);
    AppendMenu(m,MF_STRING,1,L"Open dashboard");
    AppendMenu(m,MF_STRING,2,e.state.paused?L"Resume tracking":L"Pause tracking");
    AppendMenu(m,MF_STRING,3,manual.empty()?L"Count next app until switch (reading / video)":L"Stop reading / video mode");
    AppendMenu(m,MF_SEPARATOR,0,nullptr);AppendMenu(m,MF_STRING,4,L"Exit ScreenTree");
    SetForegroundWindow(wnd);
    int cmd=TrackPopupMenu(m,TPM_RETURNCMD|TPM_RIGHTBUTTON,p.x,p.y,0,wnd,nullptr);
    DestroyMenu(m);PostMessage(wnd,WM_NULL,0,0);
    if(cmd==1)openUI();if(cmd==2)toggle();
    if(cmd==3){manual=manual.empty()?L"@next":L"";traits();}
    if(cmd==4)PostMessage(wnd,QUIT,0,0);
}
void finish(const wchar_t* reason=L"Stopped"){
    if(done)return;done=true;
    if(hook)UnhookWinEvent(hook);
    KillTimer(wnd,1);
    try{marker(reason);}catch(...){}
    if(!probe)Shell_NotifyIcon(NIM_DELETE,&tray);
    WTSUnRegisterSessionNotification(wnd);
    if(power)UnregisterPowerSettingNotification(power);
}
LRESULT CALLBACK proc(HWND w,UINT m,WPARAM wp,LPARAM lp){
    if(!engine||done)return DefWindowProc(w,m,wp,lp);
    try{
        auto& e=*engine;
        if(m==taskbar&&taskbar){icon(true);return 0;}
        switch(m){
        case WM_TIMER: tick();return 0;
        case TRAY: if(lp==WM_LBUTTONUP||lp==WM_RBUTTONUP)menu();return 0;
        case OPEN: openUI();return 1;
        case RELOAD: e.advance(sample(),true);configure();return 1;
        case PAUSE: toggle();return 1;
        case FLUSH: e.advance(sample(),true);return 1;
        case WM_APP+10:{
            // One read-only snapshot for the local dashboard. No process
            // information is returned for private, locked or excluded time.
            auto t=e.current();
            if(error||t.kind!=Active)return -1-(error?st::Unknown:t.kind);
            const auto found=e.totals.apps.find(t.app);
            ms total=found==e.totals.apps.end()?0:found->second;
            DWORD pid=t.app==L"windows desktop"?0:currentPid;
            return LRESULT(((total+1)<<32)|pid);
        }
        case RESET: e.reset(sample());daily=-1;configure();return 1;
        case MEDIA: e.advance(sample());traits();return 1;
        case WM_COPYDATA:{
            auto cd=(COPYDATASTRUCT*)lp;
            if(!cd||!number(L"sites",0)||e.state.paused||cd->cbData>254||cd->dwData<1||cd->dwData>2)return 0;
            str browser=cd->dwData==1?L"chrome.exe":L"msedge.exe";
            if(e.state.app!=browser||e.state.hidden)return 0;
            str site;
            for(DWORD i=0;i<cd->cbData;++i){
                auto ch=((unsigned char*)cd->lpData)[i];
                if(!((ch>='a'&&ch<='z')||(ch>='0'&&ch<='9')||ch=='.'||ch=='-'))return 0;
                site+=wchar_t(ch);
            }
            e.advance(sample());domain=site;domainApp=browser;domainAt=GetTickCount64();traits();return 1;
        }
        case WM_WTSSESSION_CHANGE:
            if(wp==WTS_SESSION_LOCK||wp==WTS_SESSION_UNLOCK||wp==WTS_CONSOLE_DISCONNECT||wp==WTS_CONSOLE_CONNECT||wp==WTS_REMOTE_DISCONNECT||wp==WTS_REMOTE_CONNECT){
                bool lock=wp==WTS_SESSION_LOCK||wp==WTS_CONSOLE_DISCONNECT||wp==WTS_REMOTE_DISCONNECT;
                marker(wp==WTS_SESSION_UNLOCK?L"Unlock":wp==WTS_SESSION_LOCK?L"Lock":lock?L"Disconnected":L"Connected");
                e.state.locked=lock||(wp!=WTS_SESSION_UNLOCK&&isLocked());manual.clear();changeApp(GetForegroundWindow());
            }return 0;
        case WM_POWERBROADCAST:
            if(wp==PBT_POWERSETTINGCHANGE){
                auto data=(POWERBROADCAST_SETTING*)lp;
                if(data&&data->PowerSetting==GUID_SESSION_DISPLAY_STATUS&&data->DataLength>=4){
                    bool off=*(DWORD*)data->Data==0;
                    if(off!=e.state.off){marker(off?L"Display off":L"Display on");e.state.off=off;changeApp(GetForegroundWindow());}
                }
            }else if(wp==PBT_APMSUSPEND){marker(L"Sleep");e.sleeping=true;}
            else if(wp==PBT_APMRESUMEAUTOMATIC||wp==PBT_APMRESUMESUSPEND){
                if(e.sleeping)marker(L"Resume");else e.advance(sample(),true);
                e.sleeping=false;e.state.locked=isLocked();changeApp(GetForegroundWindow());
            }return TRUE;
        case WM_TIMECHANGE: e.advance(sample(),true);return 0;
        case WM_QUERYENDSESSION: e.advance(sample(),true);return TRUE;
        case WM_ENDSESSION: if(wp){finish((lp&ENDSESSION_LOGOFF)?L"Windows sign-out":L"Windows shutdown or restart");PostQuitMessage(0);}return 0;
        case QUIT: finish(L"Exited from tray");DestroyWindow(w);PostQuitMessage(0);return 1;
        case WM_APP+9: finish(L"Recorder update");DestroyWindow(w);PostQuitMessage(0);return 1;
        case WM_CLOSE: finish();DestroyWindow(w);PostQuitMessage(0);return 1;
        }
    }catch(...){onError();if(m==WM_QUERYENDSESSION)return TRUE;return 0;}
    return DefWindowProc(w,m,wp,lp);
}
}
int WINAPI wWinMain(HINSTANCE instance,HINSTANCE,LPWSTR args,int){
    bool bg=str(args)==L"--background";
    bool diskProbe=str(args)==L"--probe-file";
    probe=str(args)==L"--probe"||diskProbe;
    wchar_t path[4096];GetModuleFileName(nullptr,path,ARRAYSIZE(path));base=path;base.resize(base.find_last_of(L"\\/")+1);
    auto cls=probe?L"ScreenTree.Probe":CLASS;
    HANDLE singleton=CreateMutex(nullptr,FALSE,probe?L"Local\\ScreenTree.Probe":L"Local\\ScreenTree.Instance.1");
    if(!singleton||GetLastError()==ERROR_ALREADY_EXISTS){
        if(!bg&&!probe){for(int i=0;i<25;i++){HWND old=FindWindow(cls,nullptr);if(old){PostMessage(old,OPEN,0,0);break;}Sleep(100);}}
        return 0;
    }
    try{
        if(!probe){
            PWSTR dir=nullptr;
            if(FAILED(SHGetKnownFolderPath(FOLDERID_LocalAppData,0,nullptr,&dir)))throw std::runtime_error("profile");
            folder=str(dir)+L"\\ScreenTree";CoTaskMemFree(dir);CreateDirectory(folder.c_str(),nullptr);
        }
        str dbPath=probe?L":memory:":folder+L"\\history.db";
        if(diskProbe){
            wchar_t temp[MAX_PATH+1]{};
            if(!GetTempPath(MAX_PATH,temp))return 3;
            dbPath=str(temp)+L"ScreenTree-probe-"+std::to_wstring(GetCurrentProcessId())+L".db";
            if(GetFileAttributes(dbPath.c_str())!=INVALID_FILE_ATTRIBUTES)return 3;
        }
        history=std::make_unique<History>(dbPath);
        WNDCLASS wc{};wc.lpfnWndProc=proc;wc.hInstance=instance;wc.lpszClassName=cls;
        wc.hIcon=LoadIcon(instance,MAKEINTRESOURCE(1));RegisterClass(&wc);
        wnd=CreateWindowEx(WS_EX_TOOLWINDOW,cls,L"ScreenTree",WS_POPUP,0,0,0,0,nullptr,nullptr,instance,nullptr);
        if(!wnd)throw std::runtime_error("window");
        media=new Media(wnd,MEDIA);
        taskbar=RegisterWindowMessage(L"TaskbarCreated");
        tray.hIcon=(HICON)LoadImage(instance,MAKEINTRESOURCE(1),IMAGE_ICON,
            GetSystemMetrics(SM_CXSMICON),GetSystemMetrics(SM_CYSMICON),LR_SHARED);
        if(!tray.hIcon)tray.hIcon=wc.hIcon;
        engine=std::make_unique<Engine>(*history,sample());
        engine->state.locked=isLocked();configure();changeApp(GetForegroundWindow());
        hook=SetWinEventHook(EVENT_SYSTEM_FOREGROUND,EVENT_SYSTEM_FOREGROUND,nullptr,switched,0,0,WINEVENT_OUTOFCONTEXT);
        power=RegisterPowerSettingNotification(wnd,&GUID_SESSION_DISPLAY_STATUS,DEVICE_NOTIFY_WINDOW_HANDLE);
        wts=WTSRegisterSessionNotification(wnd,NOTIFY_FOR_THIS_SESSION)!=0;
        if(!SetTimer(wnd,1,hook?1000:500,nullptr))throw std::runtime_error("timer");
        icon(true);marker(L"Started");
        if(!hook||!power||!wts)toast(L"Limited tracking",L"Some Windows event notifications were unavailable.");
        if(!bg&&!probe)openUI();
        MSG msg{};
        while(GetMessage(&msg,nullptr,0,0)>0){TranslateMessage(&msg);DispatchMessage(&msg);}
        finish();engine.reset();history.reset();CloseHandle(singleton);return 0;
    }catch(...){
        if(!probe)MessageBox(nullptr,L"ScreenTree could not start. Check write access to %LOCALAPPDATA%\\ScreenTree and available disk space.",L"ScreenTree",MB_ICONERROR);
        return 1;
    }
}
