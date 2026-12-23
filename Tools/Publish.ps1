# Portable Windows release. Only files from a new staging folder can enter the zip.
# SaveData in the installed copy is independent of staging and is never copied.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$out = Join-Path $root 'artifacts'
$active = Join-Path $out 'windows-x64'
$archive = Join-Path $out 'LabyrinthOfAncients-Windows-x64.zip'
$token = [Guid]::NewGuid().ToString('N')
$stage = Join-Path $out "publish-$token"
$pending = Join-Path $out "publish-$token.zip"
New-Item -ItemType Directory -Path $stage | Out-Null
dotnet publish (Join-Path $root 'LabyrinthOfAncients.csproj') -c Release -r win-x64 --self-contained true -o $stage
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }

foreach ($item in @('Играть.cmd','ASSETS.md','THIRD_PARTY_ASSETS.md','TEST_REPORT.md','CHANGELOG.md')) {
    Copy-Item -LiteralPath (Join-Path $root $item) -Destination $stage
}
# Ship the player guide with the standalone build, keeping its local attribution link usable.
$manual = Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $root 'docs/guide.md')
[IO.File]::WriteAllText((Join-Path $stage 'README.md'),$manual.Replace('](../ASSETS.md)','](ASSETS.md)'),[Text.UTF8Encoding]::new($false))
# The production notes in the portable version refer to the source repository.
# PNG images themselves are already embedded in LabyrinthOfAncients.dll.
$notes = Join-Path $stage 'ASSETS.md'
$content = Get-Content -Raw -Encoding utf8 -LiteralPath $notes
$content = $content -replace '\[([^\]]+)\]\((Tools/[^)]+)\)', '$1 (в исходниках, `$2`)'
[IO.File]::WriteAllText($notes,$content,[Text.UTF8Encoding]::new($false))

foreach ($item in @('LabyrinthOfAncients.exe','LabyrinthOfAncients.dll','coreclr.dll','NAudio.WinMM.dll',
        'NVorbis.dll','Assets/Audio/Licenses/Audio-credits.txt','Assets/Audio/Foley/impact-iron.wav',
        'Assets/Audio/Score/fairy-adventure.ogg','Assets/Audio/Ambience/crypt.ogg')) {
    if (!(Test-Path -LiteralPath (Join-Path $stage $item) -PathType Leaf)) { throw "Missing $item" }
}
$files = @(Get-ChildItem -LiteralPath $stage -File -Recurse -Force)
$relative = @{}
foreach ($file in $files) {
    $name = $file.FullName.Substring($stage.Length+1).Replace('\','/')
    if ($name -match '(^|/)SaveData/|campaign-qa\.flag|\.user$') { throw "Private path in staging: $name" }
    $relative[$name] = $file.FullName
}
foreach ($group in @('Foley','Score','Ambience','Licenses')) {
    $folder = "Assets/Audio/$group"
    foreach ($original in Get-ChildItem -LiteralPath (Join-Path $root $folder) -File) {
        $copy = $relative["$folder/$($original.Name)"]
        if (!$copy -or ((Get-FileHash -LiteralPath $copy).Hash -ne (Get-FileHash -LiteralPath $original.FullName).Hash)) {
            throw "Audio file missing or changed: $($original.Name)"
        }
    }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$pending,[IO.Compression.CompressionLevel]::Optimal,$false,[Text.Encoding]::UTF8)
$zip = [IO.Compression.ZipFile]::OpenRead($pending)
try {
    if ($zip.Entries.Count -ne $relative.Count) { throw 'Unexpected release entry count' }
    foreach ($entry in $zip.Entries) {
        $name = $entry.FullName.Replace('\','/')
        $stream = $entry.Open()
        try {
            if (!$relative.ContainsKey($name) -or
                ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $relative[$name]).Hash)) {
                throw "Zip verification failed: $name"
            }
        } finally { $stream.Dispose() }
    }
} finally { $zip.Dispose() }

if (Get-Process -Name LabyrinthOfAncients -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -eq (Join-Path $active 'LabyrinthOfAncients.exe') }) {
    throw "Active copy is open. Verified release retained at $pending"
}
foreach ($name in $relative.Keys) {
    $dest = Join-Path $active $name
    [IO.Directory]::CreateDirectory((Split-Path -Parent $dest)) | Out-Null
    Copy-Item -LiteralPath $relative[$name] -Destination $dest -Force
    if ((Get-FileHash -LiteralPath $dest).Hash -ne (Get-FileHash -LiteralPath $relative[$name]).Hash) {
        throw "Installed file does not match release: $name"
    }
}
if (Test-Path -LiteralPath $archive) {
    Move-Item -LiteralPath $pending -Destination $archive -Force
} else {
    Move-Item -LiteralPath $pending -Destination $archive
}
Write-Output "Verified $($files.Count) files in the portable archive and installed copy."
Get-FileHash -LiteralPath $archive | Format-List
# Only dispose of the scratch directory created by this invocation.
$stagePath = (Resolve-Path -LiteralPath $stage).Path
if ($stagePath -eq (Join-Path (Resolve-Path -LiteralPath $out).Path "publish-$token")) {
    Remove-Item -LiteralPath $stagePath -Recurse -Force
}
