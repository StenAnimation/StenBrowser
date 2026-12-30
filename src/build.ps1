$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$version = "1.0.4443.33"
$wv = Join-Path $PSScriptRoot "..\webview"
if (!(Test-Path "$wv\lib\net462\Microsoft.Web.WebView2.Core.dll")) {
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile ..\webview.zip
    Expand-Archive ..\webview.zip -DestinationPath $wv -Force
}
$lib = "$wv\lib\net462"
$fx = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$sdk = (dotnet --version).Trim()
$csc = "$env:ProgramFiles\dotnet\sdk\$sdk\Roslyn\bincore\csc.dll"
$opt = @("/noconfig","/nostdlib+","/nologo","/target:winexe","/langversion:latest","/platform:x64","/optimize+","/utf8output","/codepage:65001","/deterministic")
foreach ($ref in "mscorlib","System","System.Core","System.Xaml","WindowsBase","PresentationCore","PresentationFramework","System.Web.Extensions","System.Drawing","System.Xml","System.Runtime.Serialization","System.Net.Http","System.IO.Compression") { $opt += "/reference:$fx\$ref.dll" }
New-Item -Path ..\build -ItemType Directory -Force | Out-Null
dotnet $csc @opt /out:..\build\IconMaker.exe IconMaker.cs
if ($LASTEXITCODE) { throw "Icon compiler error" }
$builder=Start-Process -FilePath ..\build\IconMaker.exe -WindowStyle Hidden -WorkingDirectory $PSScriptRoot -Wait -PassThru
if ($builder.ExitCode) { throw "Icon build error" }
$opt += @("/win32icon:..\build\StenBrowser.ico","/win32manifest:StenBrowser.manifest","/resource:tor-runtime.zip,tor-runtime","/resource:valley.png,valley","/resource:Mark.txt,mark","/resource:fonts\Onest-Regular.ttf,font_onest_400","/resource:fonts\Onest-Medium.ttf,font_onest_500","/resource:fonts\Onest-SemiBold.ttf,font_onest_600","/resource:fonts\Onest-Bold.ttf,font_onest_700","/resource:$wv\runtimes\win-x64\native\WebView2Loader.dll,loader","/resource:$wv\LICENSE.txt,license","/resource:$wv\NOTICE.txt,notice")
foreach ($dll in "Microsoft.Web.WebView2.Core","Microsoft.Web.WebView2.Wpf") {
    $opt += @("/reference:$lib\$dll.dll","/resource:$lib\$dll.dll,$dll.dll")
}
$files = @("App.cs","Design.cs","WebView2Gate.cs","HomeDesign.cs","Start.cs","Browser.cs","TorWindow.cs","Library.cs","Suggestions.cs")
if ($args -contains "-Test") { $opt += "/define:QA"; $files += "..\test\Tests.cs"; $dest = "..\build\TestStenBrowser.exe" }
elseif ($args -contains "-Release") {
    New-Item -Path ..\build\Release -ItemType Directory -Force | Out-Null
    $dest = "..\build\Release\StenBrowser.exe"
} else { $dest = "..\build\StenBrowser.exe" }
dotnet $csc @opt "/out:$dest" @files
if ($LASTEXITCODE) { throw "Compiler error" }
Get-Item $dest | Select-Object Name,Length,LastWriteTime
