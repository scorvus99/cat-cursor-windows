$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"
    $version = '1.0.2903.40'
    $hash = 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'
    New-Item -ItemType Directory -Force -Path build,dist | Out-Null
    if (!(Test-Path build/sdk.zip)) {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile build/sdk.zip
    }
    if ((Get-FileHash build/sdk.zip).Hash -ne $hash) { throw 'Unexpected WebView2 SDK hash' }
    Expand-Archive build/sdk.zip -DestinationPath build/sdk -Force
    $common = @('/nologo','/codepage:65001','/target:winexe','/platform:x64','/optimize+','/win32icon:src\cat.ico')
    $core = 'build\sdk\lib\net462\Microsoft.Web.WebView2.Core.dll'
    $loader = 'build\sdk\runtimes\win-x64\native\WebView2Loader.dll'
    & $compiler @common /out:build\CatCursor.exe "/r:$core" /resource:src\view.html,view.html src\Pet.cs src\Volume.cs
    if ($LASTEXITCODE) {throw 'App build failed'}
    $files = @('build\CatCursor.exe',$core,$loader,'build\sdk\LICENSE.txt','build\sdk\NOTICE.txt')
    $resources = foreach ($file in $files) { "/resource:$file,$([IO.Path]::GetFileName($file))" }
    & $compiler @common /out:dist\CatCursor-Portable.exe @resources src\Portable.cs
    if ($LASTEXITCODE) {throw 'Portable build failed'}
    Get-FileHash dist\CatCursor-Portable.exe
} finally {
    Pop-Location
}
