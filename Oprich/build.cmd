@echo off
setlocal
cd /d "%~dp0"
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" set "FX=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FX%\csc.exe" (
  echo Microsoft .NET Framework 4.8 is required.
  exit /b 1
)
if not exist obj mkdir obj
if not exist bin mkdir bin
set "CSC=%FX%\csc.exe"
set "FLAGS=/nologo /codepage:65001 /optimize+ /r:System.Runtime.Serialization.dll"
"%CSC%" %FLAGS% /out:obj\Prepare.exe Checks\Prepare.cs || exit /b 1
obj\Prepare.exe || exit /b 1
set "WPF=/r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:System.Xaml.dll"
set "DATA=/resource:Content\Inquests.json,Inquests.json /resource:Content\Campaign.json,Campaign.json /resource:Content\Emblems.json,Emblems.json /resource:Content\Parishes.json,Parishes.json /resource:Content\Survey.json,Survey.json @obj\resources.rsp"
"%CSC%" %FLAGS% /lib:"%FX%\WPF" %WPF% %DATA% /define:VERIFY /target:exe /out:obj\Check.exe Src\*.cs Checks\Checks.cs || exit /b 1
obj\Check.exe %* || exit /b 1
"%CSC%" %FLAGS% /lib:"%FX%\WPF" %WPF% %DATA% /target:winexe /win32icon:obj\seal.ico /win32manifest:Src\app.manifest /out:bin\Oprich.exe Src\*.cs || exit /b 1
>bin\0.11.1-inquests.ok echo 0.11.1-inquests
echo Built bin\Oprich.exe
