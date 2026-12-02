@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "ASPNETCORE_ENVIRONMENT=Development"
dotnet run --project Potfilo.Web\Potfilo.Web.csproj --no-launch-profile
set "SERVER_EXIT=%ERRORLEVEL%"
popd
exit /b %SERVER_EXIT%
