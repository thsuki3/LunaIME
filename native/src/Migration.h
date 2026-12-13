#pragma once
constexpr auto styleFile=L"weasel.custom.yaml";
constexpr auto dictFile=L"luna_local.dict.yaml";
constexpr size_t beta1Size=15810548;
constexpr size_t beta2Size=16825859;
struct Migration{size_t oldSize=0;string oldStyle;};
// Only migrate byte-identical stock files from Beta 2, never user edits.
string previousStyle(string base,int index){
    constexpr const char* legacy[][4]={
        {"0xffefe2","0xcd6515","0x664528","0xffbb80"},
        {"0xf1f4de","0x787c00","0x494b21","0xccd663"},
        {"0xe4f3e5","0x387a35","0x374c32","0x97d592"},
        {"0xcff1ff","0x0066a3","0x274452","0x68c5f8"},
        {"0xdae8fe","0x1a51c4","0x2d3b58","0x7cabff"},
        {"0xefe5fc","0x6333b7","0x463358","0xbc94ff"},
        {"0xfce6ee","0xbd4475","0x613747","0xffa0c0"},
    };
    size_t pos=0;
    for(int i=0;i<4;i++){
        string key=i%2?"hilited_mark_color: ":"hilited_candidate_back_color: ";
        auto start=base.find(key,pos);
        check(start!=string::npos,L"模板不完整。");
        pos=start+key.size();
        base.replace(pos,8,legacy[index][i]);
    }
    return base;
}
void replaceKnown(const Path& dest,const string& old,const string& next){
    Path tmp=dest;
    tmp+=L".luna-"+std::to_wstring(GetCurrentProcessId())+L".tmp";
    create(tmp,next);
    try{
        check(read(dest,32000000)==old,L"文件已发生变化，已停止写入。");
        check(MoveFileExW(tmp.c_str(),dest.c_str(),MOVEFILE_REPLACE_EXISTING|MOVEFILE_WRITE_THROUGH)!=0,L"文件正在使用，稍后再试。");
    }catch(...){DeleteFileW(tmp.c_str());throw;}
}
