#include <windows.h>
#include <string>
#include <cstdio>
#include <io.h>
#include <fcntl.h>
int main(){
    _setmode(_fileno(stdin),_O_BINARY);
    unsigned n=0;
    while(fread(&n,4,1,stdin)==1){
        if(n<3||n>256)return 1;
        char buf[257]{};
        if(fread(buf,1,n,stdin)!=n)return 1;
        if(buf[0]!='"'||buf[n-1]!='"'||(buf[1]!='1'&&buf[1]!='2'))continue;
        HWND target=FindWindow(L"ScreenTree.Recorder.1",nullptr);
        COPYDATASTRUCT cd{ULONG_PTR(buf[1]-'0'),n-3,buf+2};
        if(target)SendMessageTimeout(target,WM_COPYDATA,0,(LPARAM)&cd,SMTO_ABORTIFHUNG,750,nullptr);
    }
    return 0;
}
