@echo off
setlocal
set "VSROOT="
for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%i"
if not defined VSROOT exit /b 1
call "%VSROOT%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
pushd "%~dp0src" || exit /b 1
if not exist obj mkdir obj
if not exist ..\out mkdir ..\out
cl.exe /nologo /std:c++17 /utf-8 /EHsc /W4 /O1 /MT /Foobj\Lifecycle.obj Lifecycle.cpp user32.lib advapi32.lib shell32.lib /link /out:..\out\Lifecycle.exe || exit /b 1
rc.exe /nologo /fo obj\Luna.res Luna.rc || exit /b 1
cl.exe /nologo /std:c++17 /utf-8 /EHsc /W4 /O1 /MT /guard:cf /Foobj\Luna.obj Luna.cpp obj\Luna.res user32.lib shell32.lib advapi32.lib ole32.lib comctl32.lib gdi32.lib /link /MANIFEST:EMBED /guard:cf /subsystem:windows /out:..\out\Luna.exe || exit /b 1
rc.exe /nologo /fo obj\LunaTray.res LunaTray.rc || exit /b 1
cl.exe /nologo /std:c++17 /utf-8 /EHsc /W4 /O1 /MT /guard:cf /Foobj\LunaTray.obj LunaTray.cpp obj\LunaTray.res user32.lib shell32.lib advapi32.lib ole32.lib /link /MANIFEST:EMBED /guard:cf /subsystem:windows /out:..\out\LunaTray.exe
set "result=%errorlevel%"
popd
exit /b %result%




