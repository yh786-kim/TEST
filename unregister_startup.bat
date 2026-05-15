@echo off
setlocal

:: 실행 중이면 종료
tasklist /fi "imagename eq LangHelper.exe" 2>nul | find /i "LangHelper.exe" >nul
if %errorlevel% eq 0 (
    taskkill /im LangHelper.exe /f >nul
    echo [OK] LangHelper.exe 종료했습니다.
)

:: 시작 프로그램에서 제거
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" ^
    /v "LangHelper" /f >nul 2>&1

if %errorlevel% eq 0 (
    echo [OK] 시작 프로그램에서 제거했습니다.
) else (
    echo [INFO] 등록된 항목이 없습니다.
)

endlocal
