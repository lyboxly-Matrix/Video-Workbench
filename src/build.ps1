param([string]$OutDir = "$PSScriptRoot\bin")
$ErrorActionPreference='Stop'
try{
$root="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
if (!(Test-Path "$root\csc.exe")){throw '需要 64 位 .NET Framework 4.8'}
$dir=(New-Item -ItemType Directory -Force -Path $OutDir).FullName
$exe=Join-Path $dir '视频工作台.exe'
if(Test-Path $exe){throw "目标已存在，请指定空目录，避免覆盖正在使用的版本。$exe"}
Write-Host '正在生成 Windows 桌面程序…'
& "$root\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /platform:x64 "/win32icon:$PSScriptRoot\app.ico" "/out:$exe" "/lib:$root\WPF" "/resource:$PSScriptRoot\assist.py,assist.py" "/resource:$PSScriptRoot\Style.xaml,Style.xaml" "/resource:$PSScriptRoot\aurora.png,aurora.png" "/resource:$PSScriptRoot\ruby.png,ruby.png" "/resource:$PSScriptRoot\forest.png,forest.png" "/resource:$PSScriptRoot\coast.png,coast.png" /r:System.Web.Extensions.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,Microsoft.CSharp.dll,System.Drawing.dll,System.Xml.Linq.dll "$PSScriptRoot\App.cs" "$PSScriptRoot\Glass.cs" "$PSScriptRoot\Cover.cs"
if($LASTEXITCODE -ne 0 -or !(Test-Path $exe)){throw '编译失败'}
Write-Host "已生成 $exe"
}catch{Write-Host $_ -ForegroundColor Red;exit 1}

