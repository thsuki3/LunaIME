#include "Login.h"
#include <commctrl.h>
#pragma comment(linker,"/manifestdependency:\"type='win32' name='Microsoft.Windows.Common-Controls' version='6.0.0.0' processorArchitecture='*' publicKeyToken='6595b64144ccf1df' language='*'\"")
constexpr UINT done=WM_APP+21;
bool busy=false;
HINSTANCE instance;
void alert(HWND w,const wstring& s){MessageBoxW(w,s.c_str(),L"Luna",MB_ICONWARNING);}
wstring attempt(const std::function<void()>& task){
    try{task();return {};}catch(const Error& e){return e.text;}catch(...){return L"操作失败，请检查目录权限、文件和可用空间。";}
}
void refresh(HWND w){
    CheckDlgButton(w,201,enabled()?BST_CHECKED:BST_UNCHECKED);
    CheckDlgButton(w,202,traditional()?BST_CHECKED:BST_UNCHECKED);
}
void waiting(HWND w,bool wait){
    busy=wait;
    for(int id:{201,202,203,204})EnableWindow(GetDlgItem(w,id),!wait);
    SetDlgItemTextW(w,203,wait?L"部署中…":L"重新部署");
    SetWindowTextW(w,L"Luna 设置");
}
INT_PTR CALLBACK dialog(HWND w,UINT msg,WPARAM wp,LPARAM lp){
    try{
        if(msg==WM_INITDIALOG){
            auto icon=LoadIconW(instance,MAKEINTRESOURCEW(101));
            SendMessageW(w,WM_SETICON,ICON_SMALL,(LPARAM)icon);
            SendMessageW(w,WM_SETICON,ICON_BIG,(LPARAM)icon);
            refresh(w);return TRUE;
        }
        if(msg==done){
            std::unique_ptr<wstring> err(reinterpret_cast<wstring*>(lp));
            waiting(w,false);
            if(!err->empty())alert(w,*err);
            refresh(w);
            if(err->empty())SetDlgItemTextW(w,203,L"已部署"),SetTimer(w,1,1400,nullptr);
            return TRUE;
        }
        if(msg==WM_TIMER){KillTimer(w,1);if(!busy)SetDlgItemTextW(w,203,L"重新部署");return TRUE;}
        if(msg==WM_CLOSE||(msg==WM_COMMAND&&LOWORD(wp)==IDCANCEL)){
            if(!busy)EndDialog(w,0);
            return TRUE;
        }
        if(msg!=WM_COMMAND||busy)return FALSE;
        const int id=LOWORD(wp);
        switch(id){
        case 201:enable(IsDlgButtonChecked(w,201)==BST_CHECKED);break;
        case 202:case 203:
            waiting(w,true);
            std::thread([w,flip=id==202]{
                auto err=new wstring(attempt([&]{deploy(flip);}));
                if(!PostMessageW(w,done,0,(LPARAM)err))delete err;
            }).detach();
            break;
        case 204:
            check((INT_PTR)ShellExecuteW(w,L"open",user.c_str(),nullptr,nullptr,SW_SHOWNORMAL)>32,L"无法打开用户目录。");break;
        default:return FALSE;
        }
    }catch(const Error& e){waiting(w,false);alert(w,e.text);EndDialog(w,1);}
    catch(...){alert(w,L"无法加载设置。");EndDialog(w,1);}
    return TRUE;
}
void selfTest(){
    wchar_t tmp[MAX_PATH]{};
    check(GetTempPathW(MAX_PATH,tmp)!=0,L"tmp");
    Path sandbox=Path(tmp)/(L"LunaBetaTest-"+std::to_wstring(GetCurrentProcessId()));
    check(fs::create_directory(sandbox),L"temp conflict");
    user=sandbox/L"Profile";
    prepare();prepare();
    check(!traditional(),L"mode");
    create(user/L"sentinel","user data");
    change(true,[]{check(traditional(),L"trad");});
    check(traditional(),L"trad");
    int calls=0;
    auto error=attempt([&]{change(true,[&]{if(!calls++)throw Error{L"failure"};});});
    check(error==L"failure"&&calls==2&&traditional(),L"rollback");
    change(true,[]{});
    auto cfg=user/L"default.custom.yaml";
    std::ofstream(cfg,std::ios::app)<<"# user";
    auto custom=read(cfg);
    check(!attempt(prepare).empty() && read(cfg)==custom&&read(user/L"sentinel")=="user data",L"conflict");
    check(recover({Status::Missing,0},{Status::Missing,0})&&recover({Status::Down,2},{Status::Down,2})
        &&!recover({Status::Down,1},{Status::Down,2})&&!recover({Status::Busy,0},{Status::Busy,0})
        &&!recover({Status::Unknown,0},{Status::Unknown,0}),L"login");
    HWND dlg=CreateDialogW(instance,MAKEINTRESOURCEW(200),nullptr,
        [](HWND,UINT,WPARAM,LPARAM)->INT_PTR{return FALSE;});
    check(dlg!=nullptr,L"dialog");
    check(!GetDlgItem(dlg,206)&&!GetDlgItem(dlg,210),L"unexpected controls");
    int id=201;
    for(auto label:{L"开机自启动",L"繁体输入",L"重新部署",L"打开目录"}){
        wchar_t text[50]{};
        GetDlgItemTextW(dlg,id++,text,50);
        check(!wcscmp(label,text),L"dialog label");
    }
    DestroyWindow(dlg);
    for(auto file:files)fs::remove(user/file);
    fs::remove(user/L"sentinel");fs::remove(user/L"lua");fs::remove(user);fs::remove(sandbox);
}
int WINAPI wWinMain(HINSTANCE module,HINSTANCE,LPWSTR args,int){
    instance=module;
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    InitCommonControls();
    wstring cmd=args;
    int result=0;
    auto err=attempt([&]{
        wchar_t file[MAX_PATH]{};
        auto len=GetModuleFileNameW(nullptr,file,MAX_PATH);
        check(len&&len<MAX_PATH,L"安装路径过长。");
        app=Path(file).parent_path();
        if(cmd==L"--test"){selfTest();return;}
        user=folder(CSIDL_APPDATA)/L"LunaNativeBeta"/L"Profile";
        if(cmd==L"--ensure-service"){result=login();return;}
        if(cmd==L"--install"){install();return;}
        if(cmd==L"--uninstall"){
            check(!FindWindowW(L"#32770",L"Luna 设置"),L"请先关闭 Luna 设置窗口。");uninstall();return;
        }
        if(cmd==L"--tray-deploy"){deploy(false);return;}
        if(!cmd.empty()&&cmd!=L"--system"){result=2;return;}
        check(active(),L"当前账户尚未启用此版本，请运行 Luna 安装程序。");
        if(auto w=FindWindowW(L"#32770",L"Luna 设置")){SetForegroundWindow(w);return;}
        result=int(DialogBoxW(module,MAKEINTRESOURCEW(200),nullptr,dialog));
    });
    if(err.empty())return result;
    if(cmd!=L"--ensure-service"&&cmd!=L"--test")alert(nullptr,err);
    return 1;
}
