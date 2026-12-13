// Render the actual dialog controls offscreen with a mock registry.
#define LUNA_LIFECYCLE_TEST
#include "Luna.cpp"
int wmain(){
    instance=GetModuleHandleW(nullptr);
    InitCommonControls();
    app=fs::current_path();user=app/L"profile";
    enable(true);
    auto w=CreateDialogW(instance,MAKEINTRESOURCEW(200),nullptr,dialog);
    if(!w)return 2;
    RECT r{};GetClientRect(w,&r);
    int width=r.right,height=r.bottom;
    HDC dc=CreateCompatibleDC(nullptr);
    BITMAPINFO info{};
    auto& hdr=info.bmiHeader;
    hdr.biSize=sizeof(hdr);hdr.biWidth=width;hdr.biHeight=-height;
    hdr.biPlanes=1;hdr.biBitCount=32;hdr.biCompression=BI_RGB;
    void* data=nullptr;
    HBITMAP bitmap=CreateDIBSection(dc,&info,DIB_RGB_COLORS,&data,nullptr,0);
    auto old=SelectObject(dc,bitmap);
    FillRect(dc,&r,GetSysColorBrush(COLOR_3DFACE));
    for(auto child=GetWindow(w,GW_CHILD);child;child=GetWindow(child,GW_HWNDNEXT)){
        RECT bounds;GetWindowRect(child,&bounds);
        MapWindowPoints(nullptr,w,(POINT*)&bounds,2);
        auto save=SaveDC(dc);
        SetViewportOrgEx(dc,bounds.left,bounds.top,nullptr);
        SendMessageW(child,WM_PRINT,(WPARAM)dc,PRF_CLIENT|PRF_ERASEBKGND);
        RestoreDC(dc,save);
    }
    GdiFlush();
    BITMAPFILEHEADER f{};
    f.bfType=0x4d42;f.bfOffBits=sizeof(f)+sizeof(hdr);f.bfSize=f.bfOffBits+width*height*4;
    std::ofstream out("out/settings.bmp",std::ios::binary);
    out.write((char*)&f,sizeof(f));out.write((char*)&hdr,sizeof(hdr));out.write((char*)data,width*height*4);
    SelectObject(dc,old);DeleteObject(bitmap);DeleteDC(dc);DestroyWindow(w);
    return out?0:1;
}

