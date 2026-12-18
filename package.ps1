$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
node test.cjs
if ($LASTEXITCODE) { throw 'Mock tests failed' }
& ./build.ps1
Copy-Item LICENSE dist/Kero-Canvas-LICENSE.txt
Copy-Item README.md dist/README.md
$files = @(
  'Kero Canvas.exe', 'WebView2Loader.dll',
  'Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll',
  'LICENSE.txt', 'NOTICE.txt', 'Kero-Canvas-LICENSE.txt', 'README.md'
)
Push-Location dist
try {
  foreach ($file in $files) {
    if (!(Get-Item -LiteralPath $file).Length) { throw "Missing file: $file" }
  }
  $zip = 'Kero-Canvas-win-x64.zip'
  Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
  $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
  [IO.File]::WriteAllText("$PWD/SHA256SUMS.txt", "$hash  $zip" + [char]10)
} finally {
  Pop-Location
}
if ($env:TAG) {
  & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /out:deps/UpdateTests.exe /r:System.Net.Http.dll /r:System.IO.Compression.dll /r:System.Web.Extensions.dll Update.cs UpdateTests.cs
  if ($LASTEXITCODE) { throw 'Update test compilation failed' }
  & ./deps/UpdateTests.exe dist/Kero-Canvas-win-x64.zip
  if ($LASTEXITCODE) { throw 'Update tests failed' }
}
