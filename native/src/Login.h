#pragma once
#include "Core.h"
enum class Status{Busy,Missing,Ready,Down,Unknown};
using Probe=std::pair<Status,DWORD>;
Probe inspect(const Path& server){
    Handle guard(OpenMutexW(SYNCHRONIZE,FALSE,guardName));
    if(guard.h)return {Status::Busy,0};
    DWORD desktop{},expected{};
    if(!ProcessIdToSessionId(GetCurrentProcessId(),&desktop))return {Status::Unknown,0};
    Handle snap(CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS,0));
    PROCESSENTRY32W entry{};entry.dwSize=sizeof(entry);
    if(!Process32FirstW(snap.h,&entry))return {Status::Unknown,0};
    do{
        bool deployer=!_wcsicmp(entry.szExeFile,L"WeaselDeployer.exe");
        if(!deployer&&_wcsicmp(entry.szExeFile,L"WeaselServer.exe"))continue;
        DWORD session=0;
        if(!ProcessIdToSessionId(entry.th32ProcessID,&session)||session!=desktop)continue;
        if(deployer||expected)return {Status::Busy,0};
        Handle p(OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION,FALSE,entry.th32ProcessID));
        wchar_t path[MAX_PATH]{};DWORD len=MAX_PATH;
        if(!p.h||!QueryFullProcessImageNameW(p.h,0,path,&len)||_wcsicmp(path,server.c_str()))return {Status::Unknown,0};
        expected=entry.th32ProcessID;
    }while(Process32NextW(snap.h,&entry));
    wchar_t name[256]{};DWORD n=256;
    if(!GetUserNameW(name,&n))return {Status::Unknown,0};
    wstring pipe=wstring(L"\\\\.\\pipe\\")+name+L"\\WeaselNamedPipe";
    Handle channel(CreateFileW(pipe.c_str(),GENERIC_READ|GENERIC_WRITE,0,nullptr,OPEN_EXISTING,
        SECURITY_SQOS_PRESENT|SECURITY_IDENTIFICATION|FILE_FLAG_OVERLAPPED,nullptr));
    if(channel.h==INVALID_HANDLE_VALUE){
        if(GetLastError()!=ERROR_FILE_NOT_FOUND)return {Status::Busy,0};
        return {expected?Status::Down:Status::Missing,expected};
    }
    DWORD pid{},mode=PIPE_READMODE_MESSAGE;
    if(!expected||!GetNamedPipeServerProcessId(channel.h,&pid)||pid!=expected||!SetNamedPipeHandleState(channel.h,&mode,nullptr,nullptr))
        return {Status::Unknown,0};
    auto transfer=[&](bool write,void* buf,DWORD bytes){
        Handle event(CreateEventW(nullptr,TRUE,FALSE,nullptr));
        OVERLAPPED ov{};ov.hEvent=event.h;
        DWORD count{};
        if(!event.h)return DWORD(0);
        BOOL ok=write?WriteFile(channel.h,buf,bytes,&count,&ov):ReadFile(channel.h,buf,bytes,&count,&ov);
        if(!ok&&GetLastError()==ERROR_IO_PENDING){
            if(WaitForSingleObject(event.h,2500)!=WAIT_OBJECT_0)CancelIoEx(channel.h,&ov);
            ok=GetOverlappedResult(channel.h,&ov,&count,TRUE);
        }
        return ok?count:DWORD(0);
    };
    struct Request{DWORD op,a,b;wchar_t text[2048];};
    Request r{0x8002,0,0,L"action=session\nsession.client_app=lunatray.exe\nsession.client_type=tsf\n.\n"};
    struct Reply{DWORD id;wchar_t text[131072];};
    auto reply=std::make_unique<Reply>();
    if(transfer(true,&r,sizeof(r))!=sizeof(r))return {Status::Busy,pid};
    auto len=transfer(false,reply.get(),sizeof(Reply));
    if(len<4)return {Status::Busy,pid};
    if(!reply->id)return {Status::Down,pid};
    wstring status(reply->text,(len-4)/2);
    DWORD close[]={0x8003,0,reply->id};
    if(!transfer(true,close,sizeof(close))||!transfer(false,reply.get(),sizeof(Reply)))return {Status::Busy,pid};
    if(status.find(L"status.disabled=1")!=wstring::npos||status.find(L"status.schema_id=.default")!=wstring::npos)return {Status::Down,pid};
    return {status.find(L"status.schema_id=luna_local\n")!=wstring::npos?Status::Ready:Status::Unknown,pid};
}
bool recover(Probe a,Probe b){
    return a==b&&(a.first==Status::Missing||a.first==Status::Down);
}
int login(){
    Sleep(1800);
    if(!active())return 2;
    Path exe=root()/L"WeaselServer.exe";
    verify(false);
    Probe prev{Status::Unknown,0};
    for(int i=0;i<4;++i){
        if(i)Sleep(3500);
        auto p=inspect(exe);
        if(p.first==Status::Ready)return 0;
        if(p.first==Status::Unknown)return 4;
        if(recover(prev,p)){
            Guard lock;
            if(!active())return 2;
            reload();
            return 0;
        }
        prev=p;
    }
    return 7;
}
