#requires -Version 7.4
param([ValidateSet('Preview','Master','Posters','Store')][string]$Stage='Preview',
      [string]$Chrome="$env:ProgramFiles\Google\Chrome\Application\chrome.exe",
      [int]$Workers=6)
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Push-Location $PSScriptRoot
try {
    $out=(Resolve-Path '../artifacts/marketing').Path
    if($Stage -eq 'Store'){
        & ./node_modules/@ffmpeg-installer/win32-x64/ffmpeg.exe -loglevel error -y -i "$out/penartis.mp4" -f lavfi -i anullsrc=r=48000:cl=stereo -t 48 -c:v libx264 -threads 10 -preset fast -profile:v high -pix_fmt yuv420p -b:v 50M -minrate 50M -maxrate 50M -bufsize 100M -x264-params 'nal-hrd=cbr:force-cfr=1:keyint=30:min-keyint=30:scenecut=0:bframes=2:b-adapt=0:open-gop=0:cabac=1' -c:a aac -profile:a aac_low -ar 48000 -ac 2 -b:a 384k -movflags +faststart -use_editlist 0 "$out/penartis-store.mp4"
        return
    }
    node prepare.mjs
    $common=@('render','src/index.tsx',$Stage,"--browser-executable=$Chrome","--concurrency=$Workers",'--overwrite','--log=warn','--license-key=free-license')
    switch($Stage) {
        'Preview' { & ./node_modules/.bin/remotion.cmd @common "$out/preview.mp4" --scale=0.5 --crf=18 --muted }
        'Master' { & ./node_modules/.bin/remotion.cmd @common "$out/penartis.mp4" --crf=13 --image-format=png --muted --x264-preset=fast }
        'Posters' {
            & ./node_modules/.bin/remotion.cmd @common "$PSScriptRoot/out/cards" --sequence --image-format=png
            $files=@(Get-ChildItem "$PSScriptRoot/out/cards/*.png" | Sort-Object Name)
            if($files.Count -ne 9){throw 'Unexpected still count'}
            Copy-Item -LiteralPath $files[0].FullName -Destination "$out/thumbnail.png"
            New-Item "$out/posters" -ItemType Directory -Force | Out-Null
            $names=(Get-Content -Raw src/takes.json | ConvertFrom-Json).store
            for($i=0;$i -lt 8;$i++){
                Copy-Item -LiteralPath $files[$i+1].FullName -Destination "$out/posters/$($names[$i])"
            }
        }
    }
} finally { Pop-Location }
