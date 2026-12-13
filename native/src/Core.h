#pragma once
#define UNICODE
#define _UNICODE
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <shellapi.h>
#include <shlobj.h>
#include <tlhelp32.h>
#include <filesystem>
#include <fstream>
#include <string>
#include <vector>
#include <array>
#include <thread>
#include <functional>
#include <algorithm>
namespace fs=std::filesystem;
using std::wstring;
using std::string;
using Path=fs::path;
constexpr auto weasel=L"Software\\Rime\\Weasel";
constexpr auto state=L"Software\\LunaIME\\NativeBeta";
constexpr auto run=L"Software\\Microsoft\\Windows\\CurrentVersion\\Run";
constexpr auto schema=L"luna_local.schema.yaml";
#ifdef LUNA_LIFECYCLE_TEST
constexpr auto guardName=L"Local\\LunaLifecycleTest";
#else
constexpr auto guardName=L"Local\\LunaWeaselDeploy";
#endif
constexpr auto trayClass=L"LunaIME.Tray.4E215217";
Path app,user;
struct Error {wstring text;};
void check(bool ok,const wstring& msg){ if(!ok)throw Error{msg}; }
struct Handle {
    HANDLE h;
    explicit Handle(HANDLE value):h(value){}
    Handle(const Handle&)=delete;
    ~Handle(){if(h && h!=INVALID_HANDLE_VALUE)CloseHandle(h);}
};
struct Guard: Handle {
    Guard():Handle(CreateMutexW(nullptr,FALSE,guardName)){
        check(h && GetLastError()!=ERROR_ALREADY_EXISTS,L"正在部署，请稍后再试。");
    }
};
Path folder(int id){
    wchar_t buf[MAX_PATH]{};
    check(SUCCEEDED(SHGetFolderPathW(nullptr,id,nullptr,SHGFP_TYPE_CURRENT,buf)),L"无法读取用户目录。");
    return buf;
}
#ifdef LUNA_LIFECYCLE_TEST
#include <map>
std::map<wstring,wstring> registry;
wstring get(const wchar_t* key,const wchar_t* name){return registry[wstring(key)+L"/"+name];}
void set(const wchar_t* key,const wchar_t* name,const wstring& value){registry[wstring(key)+L"/"+name]=value;}
Path root(){return L"mock";}
#else
wstring get(const wchar_t* key,const wchar_t* name,HKEY base=HKEY_CURRENT_USER,DWORD view=0){
    wchar_t value[4096]{}; DWORD n=sizeof(value);
    auto result=RegGetValueW(base,key,name,RRF_RT_REG_SZ|view,nullptr,value,&n);
    if(result==ERROR_FILE_NOT_FOUND||result==ERROR_PATH_NOT_FOUND)return {};
    check(result==ERROR_SUCCESS,L"无法安全读取注册表配置，未覆盖原值。");
    return value;
}
void set(const wchar_t* key,const wchar_t* name,const wstring& value){
    LSTATUS r=value.empty()?RegDeleteKeyValueW(HKEY_CURRENT_USER,key,name):
        RegSetKeyValueW(HKEY_CURRENT_USER,key,name,REG_SZ,value.c_str(),DWORD((value.size()+1)*sizeof(wchar_t)));
    check(r==ERROR_SUCCESS||(value.empty()&&r==ERROR_FILE_NOT_FOUND),L"无法保存当前账户的设置。");
}
Path root(){
    for(auto v:{RRF_SUBKEY_WOW6432KEY,RRF_SUBKEY_WOW6464KEY}){
        Path p=get(weasel,L"WeaselRoot",HKEY_LOCAL_MACHINE,v);
        if(p.empty())continue;
        check(p.is_absolute() && p.native().find(L"\\\\")!=0 && p.lexically_normal().filename()==L"weasel-0.17.4"
              && fs::is_regular_file(p/L"WeaselDeployer.exe") && fs::is_regular_file(p/L"WeaselServer.exe"),
              L"此测试版仅支持完整的 Weasel 0.17.4，已保留现有版本。");
        return p;
    }
    throw Error{L"未找到 Weasel 0.17.4。请重新运行 Luna 安装程序。"};
}
#endif
wstring quote(const Path& p){return L"\""+p.wstring()+L"\"";}
wstring startup(){return quote(app/L"LunaTray.exe")+L" --login";}
bool enabled(){return get(run,L"LunaNativeBeta")==startup();}
void enable(bool on){
    auto old=get(run,L"LunaNativeBeta");
    check(old.empty()||old==startup(),L"启动项已被修改，已保留。");
    set(run,L"LunaNativeBeta",on?startup():L"");
}
void real(const Path& p){
    auto a=GetFileAttributesW(p.c_str());
    check(a!=INVALID_FILE_ATTRIBUTES && !(a&FILE_ATTRIBUTE_REPARSE_POINT),L"文件缺失或为链接，已停止操作。\n"+p.wstring());
}
string read(const Path& file,size_t limit=65536){
    real(file);
    auto n=fs::file_size(file);
    check(n>0&&n<=limit,L"文件大小异常。\n"+file.wstring());
    std::ifstream f(file,std::ios::binary);
    string s(size_t(n),0);
    check(bool(f.read(s.data(),n)),L"文件读取失败。\n"+file.wstring());
    return s;
}
void create(const Path& file,const string& data){
    Handle f(CreateFileW(file.c_str(),GENERIC_WRITE,0,nullptr,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,nullptr));
    check(f.h!=INVALID_HANDLE_VALUE,L"无法创建文件，已保留原内容。\n"+file.wstring());
    DWORD written{};
    check(WriteFile(f.h,data.data(),DWORD(data.size()),&written,nullptr)&&written==data.size()&&FlushFileBuffers(f.h),L"写入失败，请检查磁盘空间。");
}
string modeData(bool trad){
    auto s=read(app/L"profile"/schema);
    auto pos=s.find("name: luna_traditional");
    check(pos!=string::npos,L"缺少繁体配置。");
    auto at=s.find("reset: 0",pos);
    check(at!=string::npos && at-pos<48,L"繁体配置已修改。");
    if(trad)s[at+7]='1';
    return s;
}
bool traditional(){
    real(user);
    auto s=read(user/schema);
    if(s==modeData(true))return true;
    check(s==modeData(false),L"检测到自定义方案，已保留修改。");
    return false;
}
void toggle(bool before){
    const Path dest=user/schema;
    real(dest);
    auto s=modeData(before), next=modeData(!before);
    auto at=std::mismatch(s.begin(),s.end(),next.begin()).first-s.begin();
    Handle f(CreateFileW(dest.c_str(),GENERIC_READ|GENERIC_WRITE,0,nullptr,OPEN_EXISTING,FILE_FLAG_OPEN_REPARSE_POINT,nullptr));
    DWORD n{}; string buf(s.size()+1,0);
    check(f.h!=INVALID_HANDLE_VALUE && ReadFile(f.h,buf.data(),DWORD(buf.size()),&n,nullptr)
        && n==s.size() && !buf.compare(0,n,s) && SetFilePointer(f.h,LONG(at),nullptr,FILE_BEGIN)==DWORD(at)
        && WriteFile(f.h,&next[at],1,&n,nullptr)&&n==1,L"无法切换简繁，请检查配置。");
}
#include "Migration.h"
constexpr const wchar_t* files[]={L"lua/luna_emoji.lua",dictFile,schema,L"luna.ico",L"luna-zh.ico",L"luna-en.ico",
    L"zh-hans-t-essay-bgc.gram",L"luna_priority.txt",L"weasel.custom.yaml",L"default.custom.yaml"};
void prepareProfile(Migration* upgraded){
    const Path parent=user.parent_path();
    fs::create_directories(parent);
    real(parent);
    if(fs::exists(user)){
        real(user);real(user/L"lua");
        size_t priorSize=0;
        string priorStyle;
        for(auto name:files){
            if(name==schema){traditional();continue;}
            auto previous=read(user/name,32000000),next=read(app/L"profile"/name,32000000);
            if(previous==next)continue;
            if(upgraded&&!wcscmp(name,dictFile)&&(previous.size()==beta1Size||previous.size()==beta2Size)
                &&next.compare(0,previous.size(),previous)==0){
                priorSize=previous.size();continue;
            }
            if(upgraded&&!wcscmp(name,styleFile)){
                for(int i=0;i<7;i++)if(previousStyle(next,i)==previous)priorStyle=previous;
                if(!priorStyle.empty())continue;
            }
            throw Error{L"检测到自定义文件，未覆盖。\n"+(user/name).wstring()};
        }
        if(priorSize){
            auto next=read(app/L"profile"/dictFile,32000000);
            replaceKnown(user/dictFile,next.substr(0,priorSize),next);
            upgraded->oldSize=priorSize;
        }
        if(!priorStyle.empty()){
            replaceKnown(user/styleFile,priorStyle,read(app/L"profile"/styleFile));
            upgraded->oldStyle=std::move(priorStyle);
        }
        return;
    }
    Path tmp=parent/(L"staging-"+std::to_wstring(GetCurrentProcessId()));
    check(fs::create_directory(tmp),L"暂存目录冲突。");
    try{
        fs::create_directory(tmp/L"lua");
        for(auto name:files){
            auto from=app/L"profile"/name;
            real(from);fs::copy_file(from,tmp/name);
        }
        check(MoveFileW(tmp.c_str(),user.c_str())!=0,L"无法完成配置导入。");
    }catch(...){
        for(auto name:files)DeleteFileW((tmp/name).c_str());
        RemoveDirectoryW((tmp/L"lua").c_str());RemoveDirectoryW(tmp.c_str());throw;
    }
}
void prepare(){prepareProfile(nullptr);}
void verify(bool full){
    Path b=user/L"build";
    real(b);
    auto header=[&](Path p,const string& sig){
        real(p);string s(40,0);std::ifstream f(p,std::ios::binary);
        check(fs::file_size(p)>64 && f.read(s.data(),40)&&s.find(sig)==0,L"词库索引损坏，请重新部署。");
        return s.substr(32,4);
    };
    check(header(b/L"luna_local.table.bin","Rime::Table/4.")==header(b/L"luna_local.prism.bin","Rime::Prism/3."),L"词库索引不匹配。");
    check(read(b/L"default.yaml",1000000).find("schema: luna_local")!=string::npos,L"Luna 全拼尚未生效。");
    if(!full)return;
    auto config=read(b/schema,1000000);
    auto pos=config.find("- name: luna_traditional");
    check(pos!=string::npos && config.substr(pos,52).find(traditional()?"reset: 1":"reset: 0")!=string::npos
        &&config.find("lua_filter@*luna_emoji")!=string::npos && config.find("luna-zh.ico")!=string::npos
        &&config.find("luna-en.ico")!=string::npos && config.find("s2t.json")!=string::npos,L"简繁、图标或 Emoji 配置没有生效。");
    auto ui=read(b/L"weasel.yaml",1000000);
    check(ui.find("display_tray_icon: false")!=string::npos&&ui.find("candidate_spacing: 26")!=string::npos,L"候选框配置没有生效。");
    check(ui.find("hilited_mark_color: 0x000000")!=string::npos &&
          ui.find("hilited_candidate_back_color: 0xededed")!=string::npos,
          L"候选框样式未恢复。");
}
enum class Wait {Detached,Deploy,Server};
#ifdef LUNA_LIFECYCLE_TEST
bool failStart=false;
string compiledStyleFixture;
void start(const Path&,wstring,Wait action){
    if(action==Wait::Deploy&&!fs::exists(user/L"build"/L"weasel.yaml"))
        create(user/L"build"/L"weasel.yaml",compiledStyleFixture);
    if(failStart && action==Wait::Detached)throw Error{L"simulated failure"};
}
#else
void start(const Path& exe,wstring args,Wait wait){
    STARTUPINFOW si{};si.cb=sizeof(si); PROCESS_INFORMATION pi{};
    auto cmd=quote(exe)+L" "+args;
    check(CreateProcessW(exe.c_str(),cmd.data(),nullptr,nullptr,FALSE,0,nullptr,exe.parent_path().c_str(),&si,&pi)!=0,L"无法启动 "+exe.filename().wstring());
    Handle proc(pi.hProcess),thread(pi.hThread);
    if(wait==Wait::Deploy){
        DWORD code=1;
        check(WaitForSingleObject(proc.h,180000)==WAIT_OBJECT_0 && GetExitCodeProcess(proc.h,&code)&&code==0,L"部署未完成，请稍后重试。");
    }else if(wait==Wait::Server){
        check(WaitForInputIdle(proc.h,15000)==0 && WaitForSingleObject(proc.h,400)==WAIT_TIMEOUT,L"输入服务尚未就绪。");
    }
}
#endif
void reload(){start(root()/L"WeaselServer.exe",L"",Wait::Server);}
void compileProfile(){
    start(root()/L"WeaselDeployer.exe",L"/deploy",Wait::Deploy);
    verify(true);
    reload();
}
void resetStyleCache(){
    // A same-second switch may leave librime using its previous compiled style.
    auto dir=user/L"build";
    real(dir);
    auto config=dir/L"weasel.yaml";
    auto saved=dir/(L"weasel.yaml.luna-"+std::to_wstring(GetCurrentProcessId()));
    bool previous=fs::exists(config);
    if(previous){
        real(config);
        check(MoveFileW(config.c_str(),saved.c_str())!=0,L"无法更新候选样式缓存。");
    }
    try{compileProfile();}
    catch(...){
        if(previous)MoveFileExW(saved.c_str(),config.c_str(),MOVEFILE_REPLACE_EXISTING);
        throw;
    }
    if(previous)DeleteFileW(saved.c_str());
}
bool active(){return get(weasel,L"RimeUserDir")==user.wstring()&&get(state,L"Owner")==app.wstring();}
void change(bool flip,const std::function<void()>& build){
    auto before=traditional();
    if(flip)toggle(before);
    try{build();}catch(...){
        if(flip){toggle(!before);try{build();}catch(...){throw Error{L"已还原简繁配置，请重新部署。"};}}
        throw;
    }
}
void deploy(bool flip){
    Guard lock;
    check(active(),L"当前未启用 Luna，已保留现有 Rime 方案。");
    prepare();
    change(flip,compileProfile);
}
void restore(){
    if(get(state,L"Owner")!=app.wstring())return;
    if(get(weasel,L"RimeUserDir")==user.wstring()){
        set(weasel,L"RimeUserDir",get(state,L"Prior"));
        try{reload();}catch(...){MessageBoxW(nullptr,L"已恢复原目录。请重新登录以重新加载输入服务。",L"Luna",MB_OK);}
    }
    if(enabled())enable(false);
    set(state,L"Owner",L"");set(state,L"Prior",L"");
}
void install(){
    Guard lock;
    root();
    check(get(state,L"Owner").empty(),L"其他 Luna 版本正在使用此账户，请先卸载该测试版。");
#ifndef LUNA_LIFECYCLE_TEST
    check(!fs::exists(folder(CSIDL_STARTUP)/L"Luna 托盘.lnk")&&!FindWindowW(trayClass,L"Luna"),L"检测到旧版 Luna。请先在旧版设置关闭开机自启动并退出旧托盘。");
#endif
    check(get(run,L"LunaNativeBeta").empty(),L"已存在同名的启动项，未覆盖。");
    auto prior=get(weasel,L"RimeUserDir");
    check(prior!=user.wstring(),L"检测到已有 Luna 目录指向，已停止安装。");
    Migration upgraded;
    try{
        prepareProfile(&upgraded);
        set(state,L"Prior",prior);
        set(state,L"Owner",app.wstring());
        set(weasel,L"RimeUserDir",user.wstring());
        if(upgraded.oldStyle.empty()||!fs::exists(user/L"build"))compileProfile();
        else resetStyleCache();
        enable(true);
        start(app/L"LunaTray.exe",L"",Wait::Detached);
    }catch(...){
        restore();
        if(!upgraded.oldStyle.empty())replaceKnown(user/styleFile,read(app/L"profile"/styleFile),upgraded.oldStyle);
        if(upgraded.oldSize){
            auto next=read(app/L"profile"/dictFile,32000000);
            replaceKnown(user/dictFile,next,next.substr(0,upgraded.oldSize));
        }
        throw;
    }
}
void uninstall(){
    Guard lock;
#ifndef LUNA_LIFECYCLE_TEST
    HWND w=FindWindowW(trayClass,L"Luna");
    if(w){
        DWORD pid=0;GetWindowThreadProcessId(w,&pid);
        Handle p(OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION|SYNCHRONIZE,FALSE,pid));
        wchar_t file[MAX_PATH]{};DWORD n=MAX_PATH;
        if(p.h&&QueryFullProcessImageNameW(p.h,0,file,&n)&&Path(file)==app/L"LunaTray.exe"){
            PostMessageW(w,WM_CLOSE,0,0);
            check(WaitForSingleObject(p.h,5000)==WAIT_OBJECT_0,L"请退出托盘后再卸载。");
        }
    }
#endif
    restore();
}

