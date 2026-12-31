$ErrorActionPreference='Stop'
$v='0.1.33'
$out="$PSScriptRoot\out"
$pub="$out\Sill"
& "$PSScriptRoot\build-web.ps1"
if(Test-Path $out){Remove-Item $out -Recurse -Force}
dotnet publish "$PSScriptRoot\Sill.Win" -c Release -r win-x64 --self-contained true -p:DebugType=none -o $pub --nologo -v q
if($LASTEXITCODE -ne 0){throw 'publish failed'}
$zip="$out\Sill-$v-win-x64.zip"
Compress-Archive -Path $pub -DestinationPath $zip
Write-Host "ok: $zip"
