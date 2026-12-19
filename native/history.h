#pragma once
#include <windows.h>
#include <winsqlite/winsqlite3.h>
#include <string>
#include <vector>
#include <map>
#include <algorithm>
#include <stdexcept>
#include <cstdint>
#include <memory>

namespace st {
using ms=long long;
using str=std::wstring;
constexpr ms DAY=86400000, EPOCH=11644473600000LL;
inline ms localNow() {
    SYSTEMTIME s; FILETIME f;
    GetLocalTime(&s); SystemTimeToFileTime(&s,&f);
    ULARGE_INTEGER t; t.LowPart=f.dwLowDateTime;t.HighPart=f.dwHighDateTime;
    return t.QuadPart/10000-EPOCH;
}
inline ms awakeNow(){ ULONGLONG n=0; QueryUnbiasedInterruptTime(&n); return n/10000; }
enum Kind { Active,Idle,Locked,Off,Asleep,Private,Excluded,Unknown };
struct Tag {
    Kind kind=Unknown;
    str app,site,media;
    bool operator==(const Tag& b) const {return kind==b.kind&&app==b.app&&site==b.site&&media==b.media;}
};
struct Span {ms a,b; Tag tag;};
struct State {
    bool paused=false,locked=false,off=false,hidden=false,watch=false;
    str app,site,media;
    Tag tag(bool idle) const {
        if(paused)return {Private};
        if(off)return {Off};
        if(locked)return {Locked};
        if(idle&&!watch)return {Idle,L"",L"",media};
        if(hidden)return {Excluded};
        if(app.empty())return {Unknown};
        return {Active,app,site,media};
    }
};
struct Snapshot {ms wall,tick,awake,lastInput;};
inline Snapshot sample() {
    LASTINPUTINFO i{sizeof(i)};
    bool ok=GetLastInputInfo(&i)!=0;
    ms tick=GetTickCount64();
    ms age=ok?DWORD(DWORD(tick)-i.dwTime):DAY;
    return {localNow(),tick,awakeNow(),tick-std::min(age,tick)};
}
class Sql {
public:
    sqlite3* db=nullptr;
    Sql(const str& file) {
        if(sqlite3_open16(file.c_str(),&db)!=SQLITE_OK) {
            sqlite3_close(db);db=nullptr;throw std::runtime_error("open");
        }
        sqlite3_busy_timeout(db,1500);
    }
    ~Sql(){sqlite3_close(db);}
    Sql(const Sql&)=delete;
    void exec(const std::string& sql){
        if(sqlite3_exec(db,sql.c_str(),nullptr,nullptr,nullptr)!=SQLITE_OK)
            throw std::runtime_error(sqlite3_errmsg(db));
    }
};
class Query {
    sqlite3_stmt* q=nullptr;
public:
    Query(Sql& d,const char* stmt){
        if(sqlite3_prepare_v2(d.db,stmt,-1,&q,nullptr)!=SQLITE_OK)throw std::runtime_error(sqlite3_errmsg(d.db));
    }
    Query(const Query&)=delete;
    ~Query(){sqlite3_finalize(q);}
    void num(int n,ms v){if(sqlite3_bind_int64(q,n,v))throw std::runtime_error("bind");}
    void string(int n,const str& s){if(sqlite3_bind_text16(q,n,s.c_str(),-1,SQLITE_TRANSIENT))throw std::runtime_error("bind");}
    bool next(){
        int rc=sqlite3_step(q);
        if(rc!=SQLITE_ROW&&rc!=SQLITE_DONE)throw std::runtime_error(sqlite3_errmsg(sqlite3_db_handle(q)));
        return rc==SQLITE_ROW;
    }
    ms get(int n){return sqlite3_column_int64(q,n);}
    str text(int n){auto s=(const wchar_t*)sqlite3_column_text16(q,n);return s?s:L"";}
};
struct Totals {
    ms day=-1,active=0;
    std::map<str,ms> apps;
    void change(ms d){if(d!=day){day=d;active=0;apps.clear();}}
    void add(const str& app,ms dt){active+=dt;apps[app]+=dt;}
};
class History {
    ms pruned=-1, lastId=-1, lastEnd=-1;
    Tag lastTag;
public:
    Sql db;
    explicit History(const str& file):db(file){
        db.exec("PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL; PRAGMA wal_autocheckpoint=32;"
                "PRAGMA secure_delete=ON; PRAGMA cache_size=-256; PRAGMA temp_store=MEMORY;"
                "CREATE TABLE IF NOT EXISTS spans(id INTEGER PRIMARY KEY AUTOINCREMENT,"
                "day INTEGER NOT NULL,a INTEGER NOT NULL,b INTEGER NOT NULL,kind INTEGER NOT NULL,"
                "app TEXT NOT NULL,site TEXT NOT NULL,media TEXT NOT NULL,"
                "CHECK(a>=0 AND a<b AND b<=86400000 AND kind BETWEEN 0 AND 7));"
                "CREATE INDEX IF NOT EXISTS spans_day ON spans(day,a);"
                "CREATE TABLE IF NOT EXISTS events(day INTEGER NOT NULL,t INTEGER NOT NULL,name TEXT NOT NULL);"
                "CREATE INDEX IF NOT EXISTS events_day ON events(day,t);"
                "CREATE TABLE IF NOT EXISTS settings(k TEXT PRIMARY KEY,v TEXT NOT NULL);");
    }
    void trim(ms d){
        if(pruned==d)return;
        auto cutoff=std::to_string(d-6);
        db.exec("DELETE FROM spans WHERE day<"+cutoff+";DELETE FROM events WHERE day<"+cutoff+";");
        sqlite3_wal_checkpoint_v2(db.db,nullptr,SQLITE_CHECKPOINT_TRUNCATE,nullptr,nullptr);
        pruned=d;
    }
    void event(ms now,const str& name){
        Query q(db,"INSERT INTO events VALUES(?,?,?)");
        q.num(1,now/DAY);q.num(2,now%DAY);q.string(3,name);q.next();
    }
    void settings(std::map<str,str>& out) {
        Query q(db,"SELECT k,v FROM settings");out.clear();
        while(q.next())out.emplace(q.text(0),q.text(1));
    }
    Totals load(ms day){
        Totals t;t.change(day);
        Query q(db,"SELECT app,sum(b-a) FROM spans WHERE day=? AND kind=0 GROUP BY app");
        q.num(1,day);while(q.next())t.add(q.text(0),q.get(1));
        return t;
    }
    void save(const std::vector<Span>& pending,ms day){
        if(!pending.empty()){
            db.exec("BEGIN IMMEDIATE");
            try {
                for(auto& x:pending){
                    ms d=x.a/DAY, a=x.a-d*DAY, b=x.b-d*DAY;
                    if(d<day-6)continue;
                    if(lastId>=0&&a&&lastEnd==x.a&&lastTag==x.tag){
                        Query q(db,"UPDATE spans SET b=? WHERE id=? AND day=? AND b=?");
                        q.num(1,b);q.num(2,lastId);q.num(3,d);q.num(4,a);q.next();
                        if(sqlite3_changes(db.db)){lastEnd=x.b;continue;}
                    }
                    Query q(db,"INSERT INTO spans(day,a,b,kind,app,site,media) VALUES(?,?,?,?,?,?,?)");
                    q.num(1,d);q.num(2,a);q.num(3,b);q.num(4,x.tag.kind);q.string(5,x.tag.app);
                    q.string(6,x.tag.site);q.string(7,x.tag.media);q.next();
                    lastId=sqlite3_last_insert_rowid(db.db);lastEnd=x.b;lastTag=x.tag;
                }
                db.exec("COMMIT");
            }catch(...){lastId=-1;sqlite3_exec(db.db,"ROLLBACK",nullptr,nullptr,nullptr);throw;}
        }
        trim(day);
    }
    ms restart(){
        lastId=-1;pruned=-1;
        Query q(db,"SELECT IFNULL(max(id),0) FROM spans");q.next();return q.get(0);
    }
    // Split the first row at the actual input timestamp. Never rewrite a
    // previous run (or clock epoch), even if local timestamps overlap.
    void toIdle(ms afterId,ms from,ms end){
        db.exec("BEGIN IMMEDIATE");
        try{
            ms d=from/DAY,a=from%DAY;
            Query split(db,"INSERT INTO spans(day,a,b,kind,app,site,media) "
                "SELECT day,a,?,kind,app,site,media FROM spans "
                "WHERE id>? AND day=? AND kind=0 AND a<? AND b>? AND b<=?");
            split.num(1,a);split.num(2,afterId);split.num(3,d);split.num(4,a);
            split.num(5,a);split.num(6,std::min(DAY,end-d*DAY));split.next();
            for(;d*DAY<end;++d,a=0){
                Query q(db,"UPDATE spans SET a=max(a,?),kind=1,app='',site='' "
                    "WHERE id>? AND day=? AND kind=0 AND b>? AND b<=?");
                q.num(1,a);q.num(2,afterId);q.num(3,d);q.num(4,a);
                q.num(5,std::min(DAY,end-d*DAY));q.next();
            }
            db.exec("COMMIT");lastId=-1;
        }catch(...){sqlite3_exec(db.db,"ROLLBACK",nullptr,nullptr,nullptr);throw;}
    }
};

// All state transitions are serialized on the Win32 message thread. Track elapsed
// time against uptime, splitting intervals at local midnight and idle boundaries.
class Engine {
    History& h;
    std::vector<Span> buffer;
    Snapshot prev{};
    ms savedAt=0,eligible=0,epochId=0;
    void append(ms a,ms b,const Tag& t){
        a=std::max(a,(b/DAY-6)*DAY);
        while(a<b){
            ms stop=std::min(b,(a/DAY+1)*DAY);
            totals.change(a/DAY);
            if(t.kind==Active)totals.add(t.app,stop-a);
            if(!buffer.empty()&&buffer.back().b==a&&a%DAY&&buffer.back().tag==t)buffer.back().b=stop;
            else buffer.push_back({a,stop,t});
            a=stop;
        }
    }
public:
    State state;
    Totals totals;
    ms idleAfter=300000;
    bool sleeping=false;
    Engine(History& source,Snapshot now):h(source){reset(now);}
    void reset(Snapshot now){
        prev=now;savedAt=now.tick;eligible=now.wall;buffer.clear();epochId=h.restart();
        h.trim(now.wall/DAY);totals=h.load(now.wall/DAY);
    }
    void flush(){
        h.save(buffer,prev.wall/DAY);buffer.clear();savedAt=prev.tick;
    }
    Snapshot cursor()const{return prev;}
    Tag current()const{return sleeping?Tag{Asleep}:state.tag(prev.tick-prev.lastInput>=idleAfter);}
    void advance(Snapshot now,bool force=false){
        if(now.tick<prev.tick)return;
        const ms dt=now.tick-prev.tick,wallDelta=now.wall-prev.wall, awake=now.awake-prev.awake;
        bool jumped=std::abs(wallDelta-dt)>1500;
        // Queued foreground events use a coarser tick clock than GetLocalTime.
        // Do not reopen milliseconds already attributed to the previous app.
        if(!jumped&&now.wall<prev.wall)now.wall=prev.wall;
        bool changedDate=prev.wall/DAY!=now.wall/DAY;
        bool missedSleep=dt-awake>1500;
        ms stop=jumped?prev.wall+dt:now.wall;
        if(sleeping){
            if(!jumped)append(prev.wall,stop,state.paused?Tag{Private}:Tag{Asleep});
        }else if(missedSleep||dt>30000){
            // No power event, or a stalled collector. Do not guess an active app.
            if(!jumped)append(prev.wall,stop,state.paused?Tag{Private}:Tag{Unknown});
        }else if(stop>prev.wall){
            bool resumed=now.lastInput>prev.lastInput;
            ms until=resumed?now.lastInput:now.tick;
            if(until-prev.lastInput>=idleAfter && state.tag(true).kind==Idle){
                ms from=std::max(eligible,prev.wall-(prev.tick-prev.lastInput));
                if(from<prev.wall){
                    flush();
                    h.toIdle(epochId,from,prev.wall);
                    totals=h.load(prev.wall/DAY);
                }
                ms resume=resumed?std::clamp(prev.wall+until-prev.tick,prev.wall,stop):stop;
                append(prev.wall,resume,state.tag(true));
                append(resume,stop,state.tag(false));
                eligible=resume;
            }else append(prev.wall,stop,state.tag(false));
        }
        if(jumped||sleeping||missedSleep||dt>30000||state.watch||state.tag(false).kind!=Active)
            eligible=now.wall;
        prev=now;totals.change(now.wall/DAY);
        if(force||changedDate||jumped||now.tick-savedAt>=5000||buffer.size()>128)flush();
        if(jumped){
            epochId=h.restart();h.event(now.wall,L"Clock change");totals=h.load(now.wall/DAY);
        }
    }
};
}
