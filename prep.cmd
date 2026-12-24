@echo off
:downloadwebview2
set "WEBVIEW2_BOOTSTRAPPER=%~dp0src\WebView2Runtime\MicrosoftEdgeWebView2Setup.exe"
if not exist "%~dp0src\WebView2Runtime" mkdir "%~dp0src\WebView2Runtime"

if exist "%WEBVIEW2_BOOTSTRAPPER%" goto webview2exists

echo Downloading the latest WebView2 Evergreen Bootstrapper...
curl.exe --fail --location --silent --show-error "https://go.microsoft.com/fwlink/p/?LinkId=2124703" --output "%WEBVIEW2_BOOTSTRAPPER%"
if ERRORLEVEL 1 goto :webview2downloadfailed
powershell.exe -NoProfile -Command "$signature = Get-AuthenticodeSignature -LiteralPath $env:WEBVIEW2_BOOTSTRAPPER; if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notlike '*Microsoft Corporation*') { exit 1 }"
if ERRORLEVEL 1 goto :webview2signaturefailed
goto :eof

:webview2exists
echo MicrosoftEdgeWebView2Setup.exe is available
goto :eof

:webview2downloadfailed
if exist "%WEBVIEW2_BOOTSTRAPPER%" del /q "%WEBVIEW2_BOOTSTRAPPER%"
echo Failed to download the WebView2 Evergreen Bootstrapper.
exit /b 1

:webview2signaturefailed
if exist "%WEBVIEW2_BOOTSTRAPPER%" del /q "%WEBVIEW2_BOOTSTRAPPER%"
echo The downloaded WebView2 Evergreen Bootstrapper does not have a valid Microsoft signature.
exit /b 1
