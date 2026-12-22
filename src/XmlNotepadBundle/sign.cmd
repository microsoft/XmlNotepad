REM build release
REM
REM run d:\tools\signcode.exe
REM sign d:\CodePlex\XmlNotepad\xmlnotepad\XmlNotepadRegistration\bin\Release\XmlNotepadRegistration.exe
REM sign d:\CodePlex\XmlNotepad\xmlnotepad\Application\bin\Release\XmlNotepad.exe
REM
REM build setup (but don't do rebuild because it will blow away the signed XmlNotepadRegistration.exe)
REM sign d:\CodePlex\XmlNotepad\xmlnotepad\XmlNotepadSetup\bin\Release\XmlNotepadSetup.msi
REM
REM Zip the output files:
REM  cab1.cab
REM  XmlNotepadSetup.msi
REM
REM and post to ftp://www.lovettsoftware.com/LovettSoftware/Downloads/XmlNotepad/
REM
set signtool=signtool.exe
copy %~dp0bin\Release\XmlNotepadBundle.exe %~dp0bin\Release\setup.exe
set SETUP=%~dp0bin\Release\setup.exe
set PATH=%PATH%;%ProgramFiles(x86)%\Windows Kits\10\bin\10.0.26100.0\x86\
echo %signtool% sign /v /debug /i "Sectigo Public Code Signing CA R36"  /t http://timestamp.sectigo.com /fd sha256 %SETUP%
%signtool% sign /v /debug /i "Sectigo Public Code Signing CA R36"  /t http://timestamp.sectigo.com /fd sha256 %SETUP%
