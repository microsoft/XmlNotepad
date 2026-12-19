# WebView2 Evergreen Bootstrapper

`MicrosoftEdgeWebView2Setup.exe` is the Microsoft Edge WebView2 Runtime Evergreen Bootstrapper. It downloads the current runtime during installation, so an internet connection is required when the runtime is missing.

The `publish.cmd` script downloads the latest bootstrapper from Microsoft's WebView2 Runtime link (`https://go.microsoft.com/fwlink/p/?LinkId=2124703`) into this directory before building. It verifies the Authenticode signature and fails the publish if the signature is invalid. The executable is intentionally ignored by Git and must not be checked in.

The WiX Burn bundle runs this bootstrapper only when registry detection finds no WebView2 Runtime. The MSIX declares WebView2 as an App Installer external dependency; the bundled executable is also available for on-demand installation when the package is installed through a mechanism that does not resolve external dependencies.
