@echo off
SETLOCAL EnableDelayedExpansion
cd %~dp0
SET ROOT=%~dp0
set WINGET_SRC=%ROOT%..\..\lovettchris\winget-pkgs
for /f "usebackq" %%i in (`%ROOT%\tools\xsl -e -s %ROOT%\src\Version\version.xsl %ROOT%\src\Version\version.props`) do (
    set VERSION=%%i
)

if "%VERSION%" == "" goto :noversion

echo ### Publishing version %VERSION%...
set SIGNMANIFESTS=true
set WINGET=1
set GITRELEASE=1
set UPLOAD=1
set CLEAN=1
set PUBLISH=%ROOT%\src\XmlNotepad\bin\Release\app.publish
set WIXBIN=%ProgramFiles% (x86)\WiX Toolset v3.14\bin
set zipfile=publish\XmlNotepadSetup.zip

:parse
if "%1"=="/nowinget" set WINGET=0
if "%1"=="/norelease" set GITRELEASE=0
if "%1"=="/noupload" set UPLOAD=0
if "%1"=="/noclean" set CLEAN=0
if "%1"=="" goto :done
shift
goto :parse

:done

gh auth status
echo ----------------------------------------------------------------------
echo Check that "gh auth status" above shows you are actively logged in as "lovettchris".
pause

where sed > nul 2>&1
if ERRORLEVEL 1 goto :nosed

if EXIST "%ROOT%\publish" rd /s /q "%ROOT%\publish"
if EXIST "%PUBLISH%" rd /s /q "%PUBLISH%"

if "%CLEAN%" == "0" goto :downloadwebview2
git clean -dfx

:downloadwebview2
set "WEBVIEW2_BOOTSTRAPPER=%ROOT%src\WebView2Runtime\MicrosoftEdgeWebView2Setup.exe"
if not exist "%ROOT%src\WebView2Runtime" mkdir "%ROOT%src\WebView2Runtime"
echo Downloading the latest WebView2 Evergreen Bootstrapper...
curl.exe --fail --location --silent --show-error "https://go.microsoft.com/fwlink/p/?LinkId=2124703" --output "%WEBVIEW2_BOOTSTRAPPER%"
if ERRORLEVEL 1 goto :webview2downloadfailed
powershell.exe -NoProfile -Command "$signature = Get-AuthenticodeSignature -LiteralPath $env:WEBVIEW2_BOOTSTRAPPER; if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notlike '*Microsoft Corporation*') { exit 1 }"
if ERRORLEVEL 1 goto :webview2signaturefailed

:build
call .\build.cmd

msbuild /target:XmlNotepad:publish src\XmlNotepad.sln /p:Configuration=Release "/p:Platform=Any CPU"
if ERRORLEVEL 1 goto :nobits
if not EXIST %PUBLISH%\XmlNotepad.application goto :nobits

move "%PUBLISH%" "%ROOT%\publish"

if not EXIST "%WIXBIN%\WixUtilExtension.dll" goto :nowix

echo Building XmlNotepadSetup.msi...
pushd src\XmlNotepadSetup
msbuild /target:build XmlNotepadSetup.wixproj /p:Configuration=Release /p:OutDir=bin\Release\
if ERRORLEVEL 1 goto :err_setup
if not EXIST bin\Release\XmlNotepadSetup.msi goto :nomsi
popd

:bundle
echo Building XmlNotepadPackage and Bundle...
msbuild /target:build src\xmlnotepadsetup.sln /p:Configuration=Release "/p:Platform=Any CPU"
if ERRORLEVEL 1 goto :noappx

if EXIST src\XmlNotepadSetup\bin\Release\XmlNotepadSetup.zip del src\XmlNotepadSetup\bin\Release\XmlNotepadSetup.zip
if "%LOVETTSOFTWARE_STORAGE_CONNECTION_STRING%" == "" goto :nokey

copy /y src\Updates\Updates.xml publish\
if ERRORLEVEL 1 goto :eof
copy /y src\Updates\Updates.xslt publish\
if ERRORLEVEL 1 goto :eof
copy /y src\Updates\Updates.xsd publish\
if ERRORLEVEL 1 goto :eofn
copy /y src\Updates\Updates.xml src\XmlNotepadSetup\bin\Release\
if ERRORLEVEL 1 goto :eof
copy /y src\Updates\Updates.xslt src\XmlNotepadSetup\bin\Release\
if ERRORLEVEL 1 goto :eof
copy /y src\Updates\Updates.xsd src\XmlNotepadSetup\bin\Release\
if ERRORLEVEL 1 goto :eof
copy /y src\Updates\Updates.xsd src\XmlNotepadBundle\bin\Release\setup.exe
if ERRORLEVEL 1 goto :eof
if exist %zipfile% del %zipfile%
pwsh -command "Compress-Archive -Path src\XmlNotepadSetup\bin\Release\* -DestinationPath %zipfile%"

set bundle=%ROOT%\src\XmlNotepadPackage\AppPackages\%VERSION%\XmlNotepadPackage_%VERSION%_Test\XmlNotepadPackage_%VERSION%_AnyCPU.msixbundle
if not EXIST %bundle% goto :noappx

if "%GITRELEASE%" == "0" goto :upload

echo Creating new release for version %VERSION%
%ROOT%\tools\xsl -e -s src\Updates\LatestVersion.xslt src\Updates\Updates.xml > notes.txt
gh release create %VERSION% "%bundle%" "%zipfile%" --notes-file notes.txt --title "Xml Notepad %VERSION%"
if ERRORLEVEL 1 goto :nogh
del notes.txt

:upload
if "%UPLOAD%" == "0" goto :winget

echo Uploading ClickOnce installer to XmlNotepad
call AzurePublishClickOnce.cmd publish downloads/XmlNotepad "%LOVETTSOFTWARE_STORAGE_CONNECTION_STRING%"
if ERRORLEVEL 1 goto :uploadfailed


echo ============ Done publishing ClickOnce installer to XmlNotepad ==============
:winget

if "%WINGET%"=="0" goto :skipwinget
if not exist %WINGET_SRC% goto :nowinget

where wingetcreate > nul 2>&1

echo prune oldest version...
WingetUpdate --target %WINGET_SRC%\manifests\m\Microsoft\XMLNotepad --prune
if ERRORLEVEL 1 goto :eof

echo publish new %VERSION%
WingetUpdate --target %WINGET_SRC%\manifests\m\Microsoft\XMLNotepad --publish %VERSION%
if ERRORLEVEL 1 goto :eof

:skipwinget
goto :eof

:noversion
echo Failed to find the VERSION in src\Version\version.props
exit /b 1

:nobits
echo '%PUBLISH%' folder not found, so the build failed, please manually run release build and publish first.
exit /b 1

:nomsi
echo 'src\XmlNotepadSetup\bin\Release\XmlNotepadSetup.msi' not found, did the build fail?
exit /b 1

:nokey
echo Please set your LOVETTSOFTWARE_STORAGE_CONNECTION_STRING
exit /b 1

:noappx
echo Please build the .msixbundle using src\XmlNotepadSetup.sln XmlNotepadPackage project, publish/create appx packages.
exit /b 1

:nosed
echo Missing sed.exe tool, please add c:\Program Files\Git\usr\bin to your PATH
exit /b 1

:installfailed
echo winget install failed
exit /b 1

:nowinget
echo Please clone git@github.com:lovettchris/winget-pkgs.git into %WINGET_SRC%
exit /b 1

:nowix
echo Please install the wixtoolset to %WIXBIN%, and add this to your PATH
exit /b 1

:webview2downloadfailed
if exist "%WEBVIEW2_BOOTSTRAPPER%" del /q "%WEBVIEW2_BOOTSTRAPPER%"
echo Failed to download the WebView2 Evergreen Bootstrapper.
exit /b 1

:webview2signaturefailed
if exist "%WEBVIEW2_BOOTSTRAPPER%" del /q "%WEBVIEW2_BOOTSTRAPPER%"
echo The downloaded WebView2 Evergreen Bootstrapper does not have a valid Microsoft signature.
exit /b 1

:err_setup
popd
echo src\XmlNotepadSetup build failed, try building inside XmlNotepadSetup.sln and ensure candle.exe command line matches this script
exit /b 1


:skipwinget
echo Skipping winget setup
exit /b 1

:uploadfailed
echo Upload to Azure failed.
exit /b 1

:gitError
echo ### error : %1
exit /b 1

:nogh
echo ### gh release failed, do you need to run gh auth login?
exit /b 1