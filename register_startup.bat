@echo off
setlocal

set "EXE=%~dp0LangHelper.exe"

if not exist "%EXE%" (
    echo [ERROR] LangHelper.exe not found: %EXE%
    pause
    exit /b 1
)

reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" ^
    /v "LangHelper" /t REG_SZ /d "\"%EXE%\"" /f >nul

if %errorlevel% neq 0 (
    echo [FAILED]
    pause
    exit /b 1
)

echo [OK] 시작 프로그램에 등록했습니다.
echo      %EXE%

:: 현재 실행 중이 아니면 바로 시작
tasklist /fi "imagename eq LangHelper.exe" 2>nul | find /i "LangHelper.exe" >nul
if %errorlevel% neq 0 (
    start "" "%EXE%"
    echo [OK] LangHelper.exe 실행했습니다.
)

endlocal
