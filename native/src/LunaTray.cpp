// Native notification icon. Text input and mode changes remain entirely in TSF/Rime.
#define UNICODE
#define _UNICODE
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <shellapi.h>
#include <shlobj.h>
#include <string>
#include <filesystem>
namespace fs = std::filesystem;

namespace {
constexpr wchar_t trayClass[] = L"LunaIME.Tray.4E215217";
constexpr UINT callback = WM_APP + 1;
constexpr UINT health = WM_APP + 2;
constexpr UINT retry = 1;
enum Command { Settings=1, UserDir, Deploy, ExitTray };
NOTIFYICONDATAW icon{};
UINT taskbarCreated;
fs::path dir;

fs::path regPath(HKEY root, const wchar_t* value, DWORD extra=0) {
    wchar_t path[2048]{};
    DWORD size = sizeof(path);
    if (RegGetValueW(root,L"Software\\Rime\\Weasel",value,
        RRF_RT_REG_SZ|RRF_RT_REG_EXPAND_SZ|extra,nullptr,path,&size) == ERROR_SUCCESS
        && fs::path(path).is_absolute()) return path;
    return {};
}

fs::path userDir() {
    auto root = regPath(HKEY_CURRENT_USER,L"RimeUserDir");
    if(!root.empty()) return root;
    wchar_t path[MAX_PATH]{};
    if(FAILED(SHGetFolderPathW(nullptr,CSIDL_APPDATA,nullptr,SHGFP_TYPE_CURRENT,path))) return {};
    return fs::path(path) / L"Rime";
}

void openItem(const fs::path& file, const wchar_t* args=nullptr) {
    if(file.empty() || reinterpret_cast<INT_PTR>(ShellExecuteW(icon.hWnd,L"open",
        file.c_str(),args,file.parent_path().c_str(),SW_SHOWNORMAL))<=32)
        MessageBoxW(icon.hWnd,L"无法打开此项，请检查 Luna 和 Rime 安装目录。",L"Luna",MB_ICONWARNING);
}

HMENU makeMenu() {
    HMENU m = CreatePopupMenu();
    if(!m) return nullptr;
    AppendMenuW(m,MF_STRING,Settings,L"Luna 设置(&S)");
    AppendMenuW(m,MF_SEPARATOR,0,nullptr);
    AppendMenuW(m,MF_STRING,UserDir,L"打开目录(&U)");
    AppendMenuW(m,MF_STRING,Deploy,L"重新部署(&R)");
    AppendMenuW(m,MF_SEPARATOR,0,nullptr);
    AppendMenuW(m,MF_STRING,ExitTray,L"退出托盘(&Q)");
    SetMenuDefaultItem(m,Settings,FALSE);
    return m;
}

void popup(POINT pt) {
    HMENU m = makeMenu();
    if(!m) return;
    SetForegroundWindow(icon.hWnd);
    UINT id = TrackPopupMenuEx(m,TPM_RETURNCMD|TPM_RIGHTBUTTON|TPM_BOTTOMALIGN|TPM_RIGHTALIGN,
                               pt.x,pt.y,icon.hWnd,nullptr);
    DestroyMenu(m);
    PostMessageW(icon.hWnd,WM_NULL,0,0);
    Shell_NotifyIconW(NIM_SETFOCUS,&icon);
    switch(id) {
        case Settings: openItem(dir/L"Luna.exe",L"--system"); break;
        case UserDir: openItem(userDir()); break;
        case Deploy: openItem(dir/L"Luna.exe",L"--tray-deploy"); break;
        case ExitTray:
            DestroyWindow(icon.hWnd); break;
    }
}

bool present(RECT& r) {
    NOTIFYICONIDENTIFIER id{};
    id.cbSize=sizeof(id);
    id.hWnd=icon.hWnd;
    id.uID=icon.uID;
    return SUCCEEDED(Shell_NotifyIconGetRect(&id,&r));
}

void publish() {
    KillTimer(icon.hWnd,retry);
    if(Shell_NotifyIconW(NIM_ADD,&icon) || Shell_NotifyIconW(NIM_MODIFY,&icon)) {
        icon.uVersion=NOTIFYICON_VERSION_4;
        Shell_NotifyIconW(NIM_SETVERSION,&icon);
    } else {
        // Explorer may not be ready yet at sign-in.
        SetTimer(icon.hWnd,retry,4000,nullptr);
    }
}

LRESULT CALLBACK proc(HWND w,UINT msg,WPARAM wp,LPARAM lp) {
    if(msg==taskbarCreated || (msg==WM_TIMER && wp==retry)) { publish(); return 0; }
    if(msg==health) {
        RECT rect{};
        return icon.hIcon && wcscmp(icon.szTip,L"Luna")==0 && present(rect);
    }
    if(msg==callback) {
        switch(LOWORD(lp)) {
            case WM_CONTEXTMENU: {
                POINT pt{static_cast<short>(LOWORD(wp)),static_cast<short>(HIWORD(wp))};
                if(pt.x==-1 && pt.y==-1) GetCursorPos(&pt);
                popup(pt);
                break;
            }
            case NIN_KEYSELECT:
            case NIN_SELECT: openItem(dir/L"Luna.exe",L"--system"); break;
        }
        return 0;
    }
    if(msg==WM_DESTROY) {
        KillTimer(w,retry);
        Shell_NotifyIconW(NIM_DELETE,&icon);
        PostQuitMessage(0);
        return 0;
    }
    return DefWindowProcW(w,msg,wp,lp);
}
}

int WINAPI wWinMain(HINSTANCE instance,HINSTANCE,LPWSTR arg,int) {
    if(!wcscmp(arg,L"--check")) {
        HWND w=FindWindowW(trayClass,L"Luna");
        DWORD_PTR ok=0;
        return w && SendMessageTimeoutW(w,health,0,0,SMTO_ABORTIFHUNG,2500,&ok) && ok ? 0 : 1;
    }
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    wchar_t path[MAX_PATH];
    DWORD n=GetModuleFileNameW(nullptr,path,MAX_PATH);
    if(!n || n>=MAX_PATH) return 2;
    dir=fs::path(path).parent_path();
    icon.cbSize=sizeof(icon);
    icon.uID=1;
    icon.uFlags=NIF_MESSAGE|NIF_ICON|NIF_TIP|NIF_SHOWTIP;
    icon.uCallbackMessage=callback;
    icon.hIcon=static_cast<HICON>(LoadImageW(instance,MAKEINTRESOURCEW(101),IMAGE_ICON,
                       GetSystemMetrics(SM_CXSMICON),GetSystemMetrics(SM_CYSMICON),LR_SHARED));
    wcscpy_s(icon.szTip,L"Luna");
    if(!icon.hIcon) return 3;
    if(!wcscmp(arg,L"--test")) {
        HMENU m=makeMenu();
        wchar_t item[50]{};
        bool ok=m && GetMenuItemCount(m)==6 && GetMenuItemID(m,2)==UserDir
            && GetMenuStringW(m,Settings,item,50,MF_BYCOMMAND) && !wcscmp(item,L"Luna 设置(&S)") && GetMenuDefaultItem(m,FALSE,0)==Settings
            && !wcscmp(icon.szTip,L"Luna") && fs::is_regular_file(dir/L"Luna.exe");
        if(m) DestroyMenu(m);
        return ok ? 0 : 4;
    }
    const bool login = !wcscmp(arg,L"--login");
    if(*arg && !login) return 5;
    HANDLE guard=CreateMutexW(nullptr,FALSE,L"Local\\LunaIME.Tray.4E215217");
    if(!guard) return 6;
    if(GetLastError()==ERROR_ALREADY_EXISTS) { CloseHandle(guard); return 0; }
    HRESULT com=CoInitializeEx(nullptr,COINIT_APARTMENTTHREADED);
    taskbarCreated=RegisterWindowMessageW(L"TaskbarCreated");
    WNDCLASSW wc{};
    wc.hInstance=instance;
    wc.lpfnWndProc=proc;
    wc.lpszClassName=trayClass;
    if(!taskbarCreated || !RegisterClassW(&wc)) return 7;
    icon.hWnd=CreateWindowExW(WS_EX_TOOLWINDOW,trayClass,L"Luna",WS_POPUP,
                             0,0,0,0,nullptr,nullptr,instance,nullptr);
    if(!icon.hWnd) return 8;
    publish();
    if(login) {
        const auto app = dir / L"Luna.exe";
        STARTUPINFOW si{sizeof(si)};
        si.dwFlags=STARTF_USESHOWWINDOW;
        si.wShowWindow=SW_HIDE;
        PROCESS_INFORMATION pi{};
        wchar_t command[]=L"Luna.exe --ensure-service";
        if(CreateProcessW(app.c_str(),command,nullptr,nullptr,FALSE,0,nullptr,dir.c_str(),&si,&pi)) {
            CloseHandle(pi.hThread);
            CloseHandle(pi.hProcess);
        }
    }
    MSG msg{};
    while(GetMessageW(&msg,nullptr,0,0)>0) {
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }
    if(SUCCEEDED(com)) CoUninitialize();
    CloseHandle(guard);
    return 0;
}

