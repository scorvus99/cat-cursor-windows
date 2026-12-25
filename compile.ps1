param([string]$EnginePath)
$ErrorActionPreference = 'Stop'
if ($EnginePath) { $EnginePath = (Resolve-Path -LiteralPath $EnginePath).Path }
Push-Location $PSScriptRoot
try {
    $compiler = "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"
    $version = '1.0.2903.40'
    $hash = 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'
    New-Item -ItemType Directory -Force -Path build,dist\v1.1.1 | Out-Null
    if (!(Test-Path build/sdk.zip)) {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile build/sdk.zip
    }
    if ((Get-FileHash build/sdk.zip).Hash -ne $hash) { throw 'Unexpected WebView2 SDK hash' }
    Expand-Archive build/sdk.zip -DestinationPath build/sdk -Force
    $common = @('/nologo','/codepage:65001','/target:winexe','/platform:x64','/optimize+','/win32icon:src\cat.ico')
    $core = 'build\sdk\lib\net462\Microsoft.Web.WebView2.Core.dll'
    $loader = 'build\sdk\runtimes\win-x64\native\WebView2Loader.dll'
    $builder = 'dist\v1.1.1\CatCursor-Builder.exe'
    $files = @('src\Pet.cs','src\Volume.cs','src\Portable.cs','src\cat.ico','src\view.html',$core,$loader,'build\sdk\LICENSE.txt','build\sdk\NOTICE.txt')
    $resources = foreach ($file in $files) { "/resource:$file,$([IO.Path]::GetFileName($file))" }
    & $compiler @common "/out:$builder" @resources src\Builder.cs
    if ($LASTEXITCODE) {throw 'Builder compilation failed'}
    Get-FileHash $builder
    if ($EnginePath) {
        $output = Join-Path $PSScriptRoot 'dist\v1.1.1\CatCursor-Offline.exe'
        if (Test-Path -LiteralPath $output) { throw 'Output exists. Choose a new path in CatCursor-Builder.exe.' }
        $proc = Start-Process -FilePath $builder -ArgumentList ('"{0}" "{1}"' -f $EnginePath,$output) -Wait -PassThru -WindowStyle Hidden
        if ($proc.ExitCode -ne 0) {throw 'Check the local app.js version and the output path.'}
        Get-FileHash $output
    }
} finally {
    Pop-Location
}
