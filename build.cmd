@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "fx=%windir%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" (
  echo Compilador do .NET Framework x64 indisponivel.
  popd
  exit /b 1
)
if not exist "dist" mkdir "dist"
"%fx%\csc.exe" /nologo /target:winexe /optimize+ /platform:x64 /out:dist\AzovOptimizer.exe /resource:src\Painel.xaml,Painel.xaml /win32icon:assets\Azov.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll /r:"%fx%\WPF\WindowsBase.dll" /r:"%fx%\WPF\PresentationCore.dll" /r:"%fx%\WPF\PresentationFramework.dll" src\Azov.cs src\Memoria.cs
set "result=%errorlevel%"
popd
exit /b %result%
