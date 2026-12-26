$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
New-Item -ItemType Directory -Force -Path bin | Out-Null
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" /r:System.Web.Extensions.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:src\float.ico /resource:src\float.ico,logo /resource:src\ui.xaml,ui "/out:bin\Action75 键盘屏助手.exe" src\app.cs src\effects.cs src\library.cs src\firework.cs src\protection.cs src\blackhole.cs
if ($LASTEXITCODE -ne 0) { throw 'C# compilation failed' }
} finally {
    Pop-Location
}
