@echo off
rem Starts the lab kit. Builds it first when it is missing or older than its source.
setlocal
set "KIT=%~dp0src\Labs.Cli\bin\Release\net10.0\Labs.Cli.dll"
if not exist "%KIT%" call :build || exit /b 1
dotnet "%KIT%" %*
if not "%ERRORLEVEL%"=="75" exit /b %ERRORLEVEL%
call :build || exit /b 1
dotnet "%KIT%" %*
exit /b %ERRORLEVEL%

:build
echo Building the lab kit. This happens once, and again after an update. 1>&2
pushd "%~dp0"
set "LOG=%TEMP%\learnforge-labs-build-%RANDOM%.txt"
dotnet build src\Labs.Cli -c Release --nologo > "%LOG%" 2>&1
set "RESULT=%ERRORLEVEL%"
popd
if not "%RESULT%"=="0" type "%LOG%" 1>&2
del "%LOG%"
if not "%RESULT%"=="0" echo The lab kit could not be built. You need the .NET SDK 10 or newer, and the internet for the first build. 1>&2
exit /b %RESULT%
