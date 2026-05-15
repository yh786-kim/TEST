@echo off
setlocal

set CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo [ERROR] csc.exe not found. Requires .NET Framework 4.
    exit /b 1
)

echo [BUILD] %CSC%
"%CSC%" ^
    /target:winexe ^
    /optimize+ ^
    /out:LangHelper.exe ^
    /reference:System.Windows.Forms.dll ^
    /reference:System.Drawing.dll ^
    LangHelper.cs

if %errorlevel% neq 0 (
    echo [FAILED]
    exit /b 1
)

for %%F in (LangHelper.exe) do echo [OK] LangHelper.exe  %%~zF bytes
endlocal
