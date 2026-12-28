@echo off
rem Usa o SDK instalado no perfil do usuario; se nao existir, usa o dotnet do PATH.
setlocal
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "DOTNET_NOLOGO=1"
set "SDK_USUARIO=%LOCALAPPDATA%\Microsoft\dotnet"
if exist "%SDK_USUARIO%\sdk" (
  set "DOTNET_ROOT=%SDK_USUARIO%"
  "%SDK_USUARIO%\dotnet.exe" %*
) else (
  dotnet.exe %*
)
exit /b %ERRORLEVEL%
