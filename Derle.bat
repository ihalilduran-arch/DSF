@echo off
chcp 65001 >nul
cd /d "%~dp0"
"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /utf8output /target:winexe /win32icon:dsf.ico /out:DSF.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Management.dll Program.cs
if %errorlevel% neq 0 (
    echo Derleme hatasi olustu!
    pause
    exit /b 1
)
echo Basariyla derlendi: DSF.exe
pause
