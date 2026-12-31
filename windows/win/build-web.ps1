$ErrorActionPreference='Stop'
$root=Resolve-Path "$PSScriptRoot\.."
$out="$PSScriptRoot\dist-web"
if(Test-Path $out){Remove-Item $out -Recurse -Force}
New-Item -ItemType Directory $out | Out-Null
$tmp="$out\out.js"
Push-Location $root
npx --yes esbuild web/pet.js --bundle --format=iife --minify --charset=utf8 --alias:three=./web/three.module.min.js --outfile=$tmp --log-level=warning
Pop-Location
if($LASTEXITCODE -ne 0){throw 'esbuild failed'}
$u=New-Object Text.UTF8Encoding($false)
$js=[IO.File]::ReadAllText($tmp,$u).Replace('</script','<\/script')
$html=[IO.File]::ReadAllText("$root\web\index.src.html",$u).Replace('/*JS*/',$js)
[IO.File]::WriteAllText("$out\index.html",$html,$u)
Remove-Item $tmp
Copy-Item "$root\web\words.json","$root\web\stations.json","$root\web\cards.html","$root\web\cards.js","$root\web\notes.html","$root\web\notes.js","$root\web\chip.html","$root\web\know.html","$root\web\fm-radio.js" $out
Copy-Item "$root\web\thumbs" "$out\thumbs" -Recurse
'ok: '+$out
