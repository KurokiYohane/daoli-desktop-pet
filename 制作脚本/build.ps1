# 编译 说的道理桌宠.exe（系统自带的 .NET Framework 编译器）
param([string]$name = "说的道理桌宠")   # 桌宠开着时 exe 写不进去，可以先编译成别的名字试
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Split-Path -Parent $here
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$fw\csc.exe" /nologo /unsafe /codepage:65001 /target:winexe /platform:x64 /optimize+ `
    "/win32manifest:$here\app.manifest" "/win32icon:$here\图标.ico" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    "/out:$out\$name.exe" (Get-ChildItem -Path $here -Filter *.cs).FullName   # 文件夹里的 .cs 全编进去，和 打安装包.py 一样
if ($LASTEXITCODE -eq 0) { Write-Host "OK -> $out\$name.exe" }
exit $LASTEXITCODE
