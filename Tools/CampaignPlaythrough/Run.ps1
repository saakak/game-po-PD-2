param([ValidateSet('mentor','gear','chartPace','pairs','isolation','byways','ascent','pressure','purse','dusk','lens','compass','chimes','legends','opening','recovery','firstSword','firstDruid','firstHook','welcome','homes','boards','roads','people','shifts','quarters','lights','progress','patrol','letters','masters','salt','motion','pace','trek','gallop','trail','roadFights','raids','aid','foes','techniques','world','express','roadAtlas','rivers','skills','dungeons','squads','walking','smith','trades','drills','patterns','supplies','gate','lake')][string]$Field, [switch]$Coast, [switch]$Descent, [switch]$Checkpoints, [switch]$Showcase, [switch]$Menu, [switch]$Trade, [switch]$Audio, [switch]$Clip, [switch]$Groups, [switch]$Tower, [switch]$Legends, [switch]$Mentor, [switch]$Lake, [switch]$Craft, [switch]$Roads, [switch]$Mastery, [switch]$Skills, [switch]$Honours,
      [ValidateSet('Swordsman','Druid','Oracle')][string]$Hero='Swordsman',[int]$Seed=1)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$target = Join-Path $PSScriptRoot 'Playthrough.targets'
$artifacts = Join-Path $root 'artifacts'
$out = Join-Path $artifacts 'campaign-playthrough'
if ($Checkpoints) { $out = Join-Path $artifacts ('descent-resume-' + [guid]::NewGuid().ToString('N').Substring(0,8)) }
if ($Showcase) { $out = Join-Path $artifacts ('showcase-playthrough-' + [guid]::NewGuid().ToString('N').Substring(0,8)) }
if ($Honours) { $out=Join-Path $artifacts ('honours-qa-' + [guid]::NewGuid().ToString('N').Substring(0,8)) }
if ($Field) { $out=Join-Path $artifacts ($Field+'-qa-' + [guid]::NewGuid().ToString('N').Substring(0,8)) }
if ($Coast) { $out=Join-Path $artifacts ('coast-qa-' + [guid]::NewGuid().ToString('N').Substring(0,8)) }
if ($Menu) { $out=Join-Path $artifacts ('title-qa-' + [guid]::NewGuid().ToString('N').Substring(0,8)) }
if ($Legends -and (!$Clip -or $Descent -or $Mastery -or $Skills -or $Craft -or $Roads -or $Lake -or $Groups -or $Tower -or $Mentor -or $Field -or $Audio -or $Coast -or $Checkpoints -or $Menu -or $Showcase -or $Honours)) { throw 'Use -Legends only with -Clip' }
if ($Mentor -and (!$Clip -or $Descent -or $Mastery -or $Skills -or $Craft -or $Roads -or $Lake -or $Groups -or $Tower -or $Field -or $Audio -or $Coast -or $Checkpoints -or $Menu -or $Showcase -or $Honours)) { throw 'Use -Mentor only with -Clip, for campaign only' }
if ($Tower -and (!$Clip -or $Descent -or $Mastery -or $Skills -or $Craft -or $Roads -or $Lake -or $Groups)) { throw 'Use -Tower only with -Clip' }
if ($Groups -and (!$Clip -or $Descent -or $Mastery -or $Skills -or $Craft -or $Roads -or $Lake)) { throw 'Use -Groups only with -Clip' }
if ($Lake -and (!$Clip -or $Descent -or $Mastery -or $Skills -or $Craft -or $Roads)) { throw 'Use -Lake only with -Clip' }
if ($Craft -and (!$Clip -or $Descent -or $Mastery -or $Skills -or $Roads)) { throw 'Use -Craft only with -Clip' }
if ($Roads -and (!$Clip -or $Descent -or $Mastery -or $Skills)) { throw 'Use -Roads only with -Clip' }
if ($Skills -and (!$Clip -or $Descent -or $Mastery)) { throw 'Use -Skills only with -Clip' }
if ($Mastery -and (!$Clip -or $Descent)) { throw 'Use -Mastery with -Clip, for campaign only' }
if ($Clip) { $out=Join-Path $artifacts $(if($Legends){'clip-legends-qa-'+[guid]::NewGuid().ToString('N').Substring(0,8)}elseif($Mentor){'clip-mentor-qa-'+[guid]::NewGuid().ToString('N').Substring(0,8)}elseif($Tower){'clip-tower-qa'}elseif($Groups){'clip-groups-qa'}elseif($Lake){'clip-lake-qa'}elseif($Craft){'clip-craft-qa'}elseif($Roads){'clip-roads-qa'}elseif($Descent){'clip-descent-qa'}elseif($Skills){'clip-skills-qa'}elseif($Mastery){'clip-mastery-qa'}else{'clip-qa'}) }
if ($Audio) { $out=Join-Path $artifacts 'audio-qa' }
dotnet build (Join-Path $root 'LabyrinthOfAncients.csproj') -c Release -o $out "-p:CustomAfterMicrosoftCommonTargets=$target" -p:NuGetAudit=false -p:IntermediateOutputPath=obj/CampaignPlaythrough/
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
New-Item -ItemType File -Path (Join-Path $out 'campaign-qa.flag') -Force | Out-Null
if ($Clip) {
    $ffmpeg = $env:FFMPEG
    if (!$ffmpeg) { $ffmpeg=Join-Path $artifacts 'foley/node_modules/@ffmpeg-installer/win32-x64/ffmpeg.exe' }
    if (!(Test-Path -LiteralPath $ffmpeg)) { throw 'Set FFMPEG to the encoder executable (only for -Clip).' }
    $scenario = if($Legends){'legends-clip'}elseif($Mentor){'mentor-clip'}elseif($Tower){'tower-clip'}elseif($Groups){'groups-clip'}elseif($Lake){'lake-clip'}elseif($Craft){'craft-clip'}elseif($Roads){'roads-clip'}elseif($Descent){'descent-clip'}elseif($Skills){'skills-clip'}elseif($Mastery){'mastery-clip'}else{'clip'}
    $fileName = if($Legends){'velis-legends.mp4'}elseif($Mentor){'velis-mentor.mp4'}elseif($Tower){'velis-tower.mp4'}elseif($Groups){'velis-groups.mp4'}elseif($Lake){'velis-lake.mp4'}elseif($Craft){'velis-craft.mp4'}elseif($Roads){'velis-roads.mp4'}elseif($Descent){'velis-descent.mp4'}elseif($Skills){'velis-skills.mp4'}elseif($Mastery){'velis-mastery.mp4'}else{'velis-gameplay.mp4'}
    dotnet (Join-Path $out 'LabyrinthOfAncients.dll') $out $scenario $ffmpeg
    if ($LASTEXITCODE -ne 0) { throw 'Clip failed' }
    & $ffmpeg -loglevel error -nostdin -y -i (Join-Path $out 'game.mp4') -i (Join-Path $out 'mix.wav') -map 0:v:0 -map 1:a:0 -c:v copy -c:a aac -b:a 224k -movflags +faststart -shortest (Join-Path $artifacts $fileName)
    if ($LASTEXITCODE -ne 0) { throw 'Mux failed' }
    return
}
if ($Audio) {
    dotnet (Join-Path $out 'LabyrinthOfAncients.dll') $artifacts audio
    if ($LASTEXITCODE -ne 0) { throw "Audio test failed" }
    return
}
if ($Field) {
    dotnet (Join-Path $out 'LabyrinthOfAncients.dll') $artifacts field $Field
    if ($LASTEXITCODE -ne 0) { throw "World test failed on $Field" }
    return
}
if ($Coast) {
    foreach ($phase in @("coast","coast-reload","coast-return")) {
        dotnet (Join-Path $out 'LabyrinthOfAncients.dll') $artifacts $phase
        if ($LASTEXITCODE -ne 0) { throw "Coast failed on $phase" }
    }
    return
}
if ($Menu) {
    foreach ($phase in @("menu","menu-reload")) {
        dotnet (Join-Path $out 'LabyrinthOfAncients.dll') $artifacts $phase
        if ($LASTEXITCODE -ne 0) { throw "Menu failed on $phase" }
    }
    return
}
if ($Checkpoints) {
    foreach ($step in 0..5) {
        dotnet (Join-Path $out 'LabyrinthOfAncients.dll') $artifacts descent $step
        if ($LASTEXITCODE -ne 0) { throw "Descent check failed on restart $step" }
    }
    return
}
$scenario = if ($Showcase) { 'showcase' } elseif ($Descent) { 'descent' } else { 'campaign' }
if ($Showcase -and $Trade) { $scenario = 'showcase-trade' }
if ($Descent) {
    dotnet (Join-Path $out 'LabyrinthOfAncients.dll') $artifacts $scenario -1 $Hero $Seed
} else {
    dotnet (Join-Path $out 'LabyrinthOfAncients.dll') $artifacts $scenario
}
if ($LASTEXITCODE -ne 0) { throw 'Campaign check failed' }
if ($Honours) {
    dotnet (Join-Path $out 'LabyrinthOfAncients.dll') $artifacts field honours
    if ($LASTEXITCODE -ne 0) { throw 'Guild progression after the campaign failed' }
}
