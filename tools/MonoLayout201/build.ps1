param([Parameter(Mandatory=$true)][string]$Core,[Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
$cs="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fx=Split-Path $cs
$core=(Resolve-Path -LiteralPath $Core).Path
$dest=(New-Item -ItemType Directory -Force -Path $Output).FullName
if($core -eq $dest -or (Test-Path "$dest\MonoMod.Utils.dll")) {throw 'Use an empty staging directory'}
Copy-Item -LiteralPath "$core\Mono.Cecil.dll" -Destination $dest
$flags=@('/nologo','/noconfig','/nostdlib','/langversion:5','/optimize+','/warn:4','/warnaserror')
& $cs @flags "/r:$env:WINDIR\Microsoft.NET\Framework64\v2.0.50727\mscorlib.dll" /target:library "/out:$dest\Layout.dll" "$PSScriptRoot\Layout.cs"
if($LASTEXITCODE){throw 'Layout build failed'}
& $cs @flags "/r:$fx\mscorlib.dll" /target:exe "/r:$fx\System.dll" "/r:$fx\System.Core.dll" "/r:$dest\Mono.Cecil.dll" "/out:$dest\Build.exe" "$PSScriptRoot\Build.cs"
if($LASTEXITCODE){throw 'Tool build failed'}
& "$dest\Build.exe" "$core\MonoMod.Utils.dll" "$dest\Layout.dll" "$dest\MonoMod.Utils.dll"
if($LASTEXITCODE){throw 'Backport verification failed'}
Get-FileHash "$dest\MonoMod.Utils.dll"