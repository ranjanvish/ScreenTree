#pragma once
#include "media_id.h"
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Foundation.Collections.h>
#include <winrt/Windows.Media.Control.h>
#include <algorithm>
#include <atomic>
#include <mutex>
#include <thread>
#include <vector>
// Optional media worker. No track title, artist, cover art or playback commands.
class Media {
    using Manager=winrt::Windows::Media::Control::GlobalSystemMediaTransportControlsSessionManager;
    using Status=winrt::Windows::Media::Control::GlobalSystemMediaTransportControlsSessionPlaybackStatus;
    using Session=winrt::Windows::Media::Control::GlobalSystemMediaTransportControlsSession;
    HWND target;
    UINT msg;
    std::mutex lock;
    std::vector<std::wstring> playing;
    HANDLE change=CreateEvent(nullptr,FALSE,FALSE,nullptr);
    std::atomic_bool enabled{false};
    std::once_flag first;
    void worker(){
        try{
            winrt::init_apartment(winrt::apartment_type::multi_threaded);
            while(true){
                if(!enabled){WaitForSingleObject(change,INFINITE);continue;}
                try{
                    auto m=Manager::RequestAsync().get();
                    if(!m)throw std::runtime_error("media unavailable");
                    auto signal=[this](auto&&,auto&&){SetEvent(change);};
                    auto s=m.SessionsChanged(winrt::auto_revoke,signal);
                    while(enabled){
                        std::vector<Session::PlaybackInfoChanged_revoker> subscriptions;
                        std::vector<std::wstring> list;
                        for(auto const& session:m.GetSessions()){
                            try{
                                subscriptions.emplace_back(session.PlaybackInfoChanged(winrt::auto_revoke,signal));
                                auto info=session.GetPlaybackInfo();
                                if(!info||info.PlaybackStatus()!=Status::Playing)continue;
                                auto id=st::mediaId(std::wstring(session.SourceAppUserModelId()));
                                if(!id.empty()&&id.size()<160)list.push_back(id);
                            }catch(...){}
                        }
                        {
                            std::lock_guard<std::mutex> guard(lock);
                            if(playing!=list){playing.swap(list);PostMessage(target,msg,0,0);}
                        }
                        WaitForSingleObject(change,60000);
                    }
                }catch(...){WaitForSingleObject(change,60000);}
            }
        }catch(...){}
    }
public:
    Media(HWND w,UINT m):target(w),msg(m){}
    void set(bool value){
        if(value==enabled)return;
        enabled=value;
        {std::lock_guard<std::mutex> guard(lock);playing.clear();}
        if(value)std::call_once(first,[this]{std::thread([this]{worker();}).detach();});
        SetEvent(change);
    }
    std::vector<std::wstring> sources(){
        std::lock_guard<std::mutex> guard(lock);
        return enabled?playing:std::vector<std::wstring>{};
    }
};
