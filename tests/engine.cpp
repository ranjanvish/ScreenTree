#include "../native/history.h"
#include "../native/media_id.h"
#include <iostream>
#include <filesystem>
using namespace st;
int checks=0;
void check(bool ok,const char* name){++checks;if(!ok){std::cerr<<"FAIL "<<name<<"\n";exit(1);}}
ms count(History& h,const char* sql){Query q(h.db,sql);q.next();return q.get(0);}
Snapshot at(ms v,ms idle=0){return {100*DAY+v,DAY+v,DAY+v,DAY+v-idle};}
int wmain(int argc,wchar_t** argv){
    namespace fs=std::filesystem;
    if(argc==3&&str(argv[1])==L"--cut"){
        History h(argv[2]);Engine e(h,at(0));e.state.app=L"test.exe";
        for(int i=1;i<=13;++i)e.advance(at(i*1000));
        TerminateProcess(GetCurrentProcess(),77);
        return 1;
    }
    try {
        check(mediaId(L"Chrome.UserData.Profile5")==L"chrome.exe","observed Chrome profile");
        check(mediaId(L"Chrome")==L"chrome.exe"&&mediaId(L"Chrome.UserData.Default")==L"chrome.exe","Chrome default");
        check(mediaId(L"Brave")==L"brave.exe"&&mediaId(L"Brave.UserData.Profile 27")==L"brave.exe","Brave profiles");
        check(mediaId(L"Microsoft.Edge")==L"msedge.exe"&&mediaId(L"MSEdge.UserData.Profile9")==L"msedge.exe","Edge profiles");
        check(mediaId(L"C:\\Apps\\Chrome.EXE")==L"chrome.exe"&&mediaId(L"msedgewebview2.exe")!=L"msedge.exe"&&
              mediaId(L"notchrome.profile")!=L"chrome.exe"&&mediaId(L"Bravery")!=L"brave.exe","exact browser boundaries");
        for(auto app:{L"chrome.exe",L"brave.exe",L"msedge.exe"}){
            History play(L":memory:");Engine player(play,at(0));
            player.state.app=app;
            auto source=mediaId(std::wstring(app).substr(0,std::wstring(app).size()-4)+L".UserData.Profile51");
            player.state.watch=source==player.state.app;
            for(ms t=5000;t<=310000;t+=5000)player.advance(at(t,t));
            check(player.current().kind==Active&&play.load(100).apps[app]==310000,"foreground playback past five minutes");
            player.state.watch=false;
            player.advance(at(315000,315000),true);
            check(player.current().kind==Idle&&play.load(100).active==310000,"pause preserves playback");
            player.state.app=std::wstring(app)==L"chrome.exe"?L"brave.exe":L"chrome.exe";
            player.state.watch=source==player.state.app;
            player.state.media=source;
            for(ms t=320000;t<=630000;t+=5000)player.advance(at(t,t-320000));
            check(player.current().kind==Idle&&play.load(100).active==310000&&
                  count(play,"SELECT sum(b-a) FROM spans WHERE kind=1")==320000,"other browser playback cannot defeat idle");
        }
        str file=(fs::temp_directory_path()/(L"ScreenTree-test-"+std::to_wstring(GetCurrentProcessId())+L".db")).wstring();
        str cmd=L"\""+str(argv[0])+L"\" --cut \""+file+L"\"";
        STARTUPINFOW si{sizeof(si)};PROCESS_INFORMATION pi{};
        check(CreateProcessW(nullptr,cmd.data(),nullptr,nullptr,FALSE,CREATE_NO_WINDOW,nullptr,nullptr,&si,&pi),"launch test child");
        WaitForSingleObject(pi.hProcess,10000);DWORD code;GetExitCodeProcess(pi.hProcess,&code);
        CloseHandle(pi.hProcess);CloseHandle(pi.hThread);check(code==77,"unexpected exit");
        {
            History h(file);
            check(h.load(100).active==10000,"hard stop salvages checkpoints");
            Engine e(h,at(7200000));e.state.app=L"test.exe";e.advance(at(7206000),true);
            check(h.load(100).active==16000,"2h offline gap excluded");
            check(count(h,"SELECT count(*) FROM spans")==2,"restart not merged");
            e.reset(at(DAY-2000));e.state.app=L"other.exe";e.advance(at(DAY+3000),true);
            check(h.load(100).active==18000&&h.load(101).active==3000,"midnight split");
            check(e.totals.active==3000,"new daily counters");
            for(int i=0;i<7;i++){e.reset(at((i+2)*DAY));e.advance(at((i+2)*DAY+1000),true);}
            check(count(h,"SELECT count(DISTINCT day) FROM spans")==7,"seven local dates retained");
            check(count(h,"SELECT min(day) FROM spans")==102,"oldest dates deleted");
            h.event(102*DAY,L"Start");e.reset(at(9*DAY));check(count(h,"SELECT count(*) FROM events")==0,"prune events");
            Query q(h.db,"PRAGMA integrity_check");check(q.next()&&q.text(0)==L"ok","integrity");
        }
        fs::remove(file);
        History h(L":memory:");Engine e(h,at(0));e.state.app=L"editor.exe";e.idleAfter=5000;
        e.advance(at(8000,8000));e.advance(at(9000,100),true);
        check(h.load(100).active==100&&count(h,"SELECT sum(b-a) FROM spans WHERE kind=1")==8900,"idle correction and input resume");
        e.state.locked=true;e.advance(at(11000));e.state.locked=false;
        e.state.off=true;e.advance(at(12000));e.state.off=false;
        e.sleeping=true;e.advance(at(7200000));e.sleeping=false;
        e.state.paused=true;e.advance(at(7205000));e.state.paused=false;
        e.state.hidden=true;e.advance(at(7206000),true);e.state.hidden=false;
        check(h.load(100).active==100,"sleep/lock/off/pause/exclude not active");
        check(count(h,"SELECT COUNT(*) FROM spans WHERE kind!=0 AND app!=''")==0,"private fields blank");
        check(count(h,"SELECT sum(b-a) FROM spans")==7206000,"continuous coverage");
        e.state.app=L"viewer.exe";e.state.watch=true;e.advance(at(7216000,10000),true);
        check(h.load(100).apps[L"viewer.exe"]==10000,"video override");
        e.state.watch=false;e.state.app=L"chrome.exe";e.state.site=L"example.test";
        e.advance(at(7217000));e.advance(at(7218000),true);
        check(count(h,"SELECT sum(b-a) FROM spans WHERE site!=''")==1000,"browser subinterval");
        auto c=at(7219000);c.wall+=3600000;e.advance(c,true);
        check(h.load(100).active==12100,"wall clock jump not billed");
        History retro(L":memory:");Engine r(retro,at(DAY-5000));r.idleAfter=5000;
        r.state.app=L"chrome.exe";r.state.site=L"example.test";r.state.media=L"spotify";
        r.advance(at(DAY-1000,2000),true);
        r.state.app=L"brave.exe";r.state.site.clear();r.advance(at(DAY+1500,4500),true);
        check(retro.load(101).active==1500,"provisional foreground time");
        r.advance(at(DAY+2000,5000),true);
        check(retro.load(100).active==2000&&retro.load(101).active==0&&r.totals.active==0,"correct across midnight");
        check(count(retro,"SELECT sum(b-a) FROM spans WHERE kind=1 AND site='' AND app='' AND media='spotify'")==5000,"background playback never billed");
        r.advance(at(DAY+3000,250));r.state.watch=true;
        r.advance(at(DAY+7000,4250),true);r.state.watch=false;
        r.advance(at(DAY+10000,7250),true);
        check(retro.load(101).active==4250,"protected viewing survives later correction");
        check(count(retro,"SELECT sum(b-a) FROM spans")==15000,"correction preserves coverage");
        History isolated(L":memory:");Engine u(isolated,at(0));u.state.app=L"first.exe";u.idleAfter=5000;
        u.advance(at(4500),true);u.reset(at(0));u.state.app=L"second.exe";
        u.advance(at(3000,3000),true);u.advance(at(6000,250),true);
        check(isolated.load(100).apps[L"first.exe"]==4500&&isolated.load(100).apps[L"second.exe"]==250,"resume between samples and previous run untouched");
        History jitter(L":memory:");Engine j(jitter,at(0));j.state.app=L"first.exe";
        j.advance(at(1000));auto late=at(1001);late.wall-=10;j.advance(late);
        j.state.app=L"second.exe";j.advance(at(2000),true);
        check(jitter.load(100).active==2000,"queued event clock jitter must not double count");
        auto sync=at(3000);sync.wall+=8*3600000;j.advance(sync,true);
        check(jitter.load(100).active==3000,"boot clock sync excludes offline hours");
        History fast(L":memory:");Engine f(fast,at(0));
        for(int i=0;i<10000;i++){f.state.app=(i%2?L"A":L"B");f.advance(at(i*12+12));}
        f.flush();
        check(fast.load(100).active==120000&&fast.load(100).apps[L"A"]==60000,"10000 rapid switches");
        check(count(fast,"SELECT count(*) FROM spans")==10000,"no switches lost");
        History week(L":memory:");Engine g(week,at(0));g.state.app=L"work.exe";
        for(int i=1;i<=8*24*3600/5;++i)g.advance(at(i*5000));
        check(count(week,"SELECT sum(b-a) FROM spans")==DAY*6,"eight complete days at midnight");
        check(count(week,"SELECT count(*) FROM spans")==6,"one row per uninterrupted day");
        g.advance(at(8*DAY+2345),true);
        check(count(week,"SELECT count(DISTINCT day) FROM spans")==7,"six dates plus today");
        check(week.load(108).active==2345,"sub-second accuracy after midnight");
        g.sleeping=true;g.advance(at(9*DAY+1000),true);g.sleeping=false;
        check(week.load(109).active==0&&count(week,"SELECT sum(b-a) FROM spans WHERE day=109 AND kind=4")==1000,"sleep over midnight");
        g.state.app=L"unicode-हिंदी.exe";g.advance(at(9*DAY+3000),true);
        check(week.load(109).apps[L"unicode-हिंदी.exe"]==2000,"Unicode app");
        auto stalled=at(9*DAY+65000);stalled.awake-=60000;g.advance(stalled,true);
        check(week.load(109).active==2000,"missed suspend guarded");
        g.reset(at(21*DAY));check(count(week,"SELECT COUNT(*) FROM spans")==0,"long outage clears expired dates");
        std::cout<<"PASS "<<checks<<" checks: durability, daily splits, retention, states, precision, rapid switches.\n";
    }catch(std::exception& ex){std::cerr<<ex.what()<<"\n";return 1;}
}
