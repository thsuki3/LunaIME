// This target cannot write registry values, start a service or close the user's tray.
#define LUNA_LIFECYCLE_TEST
#include "Core.h"
#include <iostream>
int wmain(int argc,wchar_t** argv){
    if(argc!=3)return 2;
    app=argv[1];user=argv[2];
    try{
        verify(true);
        compiledStyleFixture=read(user/L"build"/L"weasel.yaml",1000000);
        auto next=read(user/dictFile,32000000);
        const auto standard=read(user/styleFile);
        for(int i=-1;i<7;i++){
            auto old=next.substr(0,i<0?beta1Size:beta2Size);
            auto prior=i<0?standard:previousStyle(standard,i);
            replaceKnown(user/dictFile,next,old);
            replaceKnown(user/styleFile,standard,prior);
            failStart=true;
            try{install();throw Error{L"unexpected success"};}
            catch(const Error& e){if(e.text!=L"simulated failure")throw;}
            check(read(user/dictFile,32000000)==old&&read(user/styleFile)==prior,L"migration rollback");
            failStart=false;
            install();
            check(read(user/dictFile,32000000)==next&&read(user/styleFile)==standard,L"migration");
            uninstall();
        }
        auto custom=standard+"# user";
        replaceKnown(user/styleFile,standard,custom);
        try{install();throw Error{L"unexpected success"};}
        catch(const Error& e){if(e.text.find(L"检测到自定义文件")!=0)throw;}
        check(read(user/styleFile)==custom,L"user style");
        replaceKnown(user/styleFile,custom,standard);
        const wstring previous=L"D:\\Other input\\Rime";
        for(auto path:{wstring(),previous}){
            set(weasel,L"RimeUserDir",path);
            install();
            check(active()&&enabled(),L"install");
            enable(false);check(!enabled(),L"disable");
            enable(true);uninstall();
            check(!enabled()&&get(weasel,L"RimeUserDir")==path&&get(state,L"Owner").empty(),L"uninstall");
        }
        failStart=true;
        bool caught=false;
        try{install();}catch(const Error& e){caught=e.text==L"simulated failure";}
        check(caught&&!enabled()&&get(weasel,L"RimeUserDir")==previous&&get(state,L"Owner").empty(),L"rollback");
        failStart=false;
        install();
        set(weasel,L"RimeUserDir",L"D:\\Other");
        uninstall();
        check(get(weasel,L"RimeUserDir")==L"D:\\Other"&&!enabled(),L"external directory change");
        std::cout<<"Lifecycle tests passed: stock, custom, startup, rollback, external changes\n";
        return 0;
    }catch(const Error& e){
        std::cout<<Path(e.text).u8string()<<std::endl;return 1;
    }
}
