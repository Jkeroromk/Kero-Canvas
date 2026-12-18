$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force deps,dist | Out-Null
$tag = $env:TAG
if (!$tag) { $tag = 'v0.0.0' }
if ($tag -cnotmatch '^v\d+\.\d+\.\d+$') { throw 'Expected TAG like v0.1.4' }
'[assembly: System.Reflection.AssemblyVersion("' + $tag.Substring(1) + '.0")]' | Set-Content deps/Version.cs -Encoding ascii
if (!(Test-Path deps/wv.zip)) {
 Invoke-WebRequest https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.4402.50/microsoft.web.webview2.1.0.4402.50.nupkg -OutFile deps/wv.zip
}
if ((Get-FileHash deps/wv.zip).Hash -ne 'CE932A5FC2E49A050839434EEC3D31F8FF0B7CB8E2FFCC79CB541B256F4B1F2B'){throw 'Package hash mismatch'}
if (!(Test-Path deps/wv/lib)){Expand-Archive deps/wv.zip deps/wv -Force}
Copy-Item deps/wv/lib/net462/Microsoft.Web.WebView2.Core.dll,deps/wv/lib/net462/Microsoft.Web.WebView2.WinForms.dll,deps/wv/runtimes/win-x64/native/WebView2Loader.dll,deps/wv/LICENSE.txt,deps/wv/NOTICE.txt dist
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:frog.ico /platform:x64 /out:"dist/Kero Canvas.exe" /resource:home.html /resource:sync.js /resource:details.js /resource:views.js /r:dist/Microsoft.Web.WebView2.Core.dll /r:dist/Microsoft.Web.WebView2.WinForms.dll /r:System.Net.Http.dll /r:System.IO.Compression.dll /r:System.Web.Extensions.dll App.cs Update.cs deps\Version.cs
if ($LASTEXITCODE){throw 'Build failed'}
