@echo off
setlocal
set "VSROOT="
for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%i"
if not defined VSROOT exit /b 1
call "%VSROOT%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
pushd "%~dp0src" || exit /b 1
if not exist obj mkdir obj
if not exist ..\out mkdir ..\out
cl.exe /nologo /std:c++17 /utf-8 /EHsc /W4 /O1 /MT /guard:cf /Foobj\Preview.obj Preview.cpp obj\Luna.res user32.lib shell32.lib advapi32.lib ole32.lib comctl32.lib gdi32.lib /link /MANIFEST:EMBED /guard:cf /subsystem:console /out:..\out\Preview.exe || exit /b 1
popd
