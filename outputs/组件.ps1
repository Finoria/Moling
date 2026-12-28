# App-local, version-pinned tools. No environment changes or system installs.
param([switch]$Video)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$here=Join-Path (Split-Path -Parent $PSScriptRoot) 'work\workshop'
New-Item -Path $here -ItemType Directory -Force | Out-Null
function Get-MolingComponent([string]$Name,[string]$Uri,[string]$Digest) {
    $file=Join-Path $here $Name
    if (!(Test-Path -LiteralPath $file) -or (Get-FileHash -LiteralPath $file).Hash -ne $Digest) {
        $tmp=$file+'.'+[Guid]::NewGuid().ToString('N')+'.tmp'
        try {
            [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
            $ProgressPreference='SilentlyContinue'
            Invoke-WebRequest -Uri $Uri -UseBasicParsing -OutFile $tmp
            if((Get-FileHash -LiteralPath $tmp).Hash -ne $Digest){throw "文件校验失败 $Name"}
            Move-Item -LiteralPath $tmp -Destination $file -Force
        } finally {if(Test-Path -LiteralPath $tmp){Remove-Item -LiteralPath $tmp}}
    }
    return [IO.Compression.ZipFile]::OpenRead($file)
}
if ($Video) {
    $pack=Get-MolingComponent 'media.zip' 'https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip' 'b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd'
    try {
        $target=Join-Path $env:LOCALAPPDATA 'Moling\Tools\ffmpeg-9.1'
        New-Item -Path $target -ItemType Directory -Force | Out-Null
        foreach($item in $pack.Entries){
            if ($item.FullName -match '/(bin/ffmpeg.exe|LICENSE|README)(\.txt)?$') {
                [IO.Compression.ZipFileExtensions]::ExtractToFile($item,(Join-Path $target $item.Name),$true)
            }
        }
        Get-Item -LiteralPath (Join-Path $target 'ffmpeg.exe')
    } finally {$pack.Dispose()}
    return
}
$pack=Get-MolingComponent 'zxing.zip' 'https://api.nuget.org/v3-flatcontainer/zxing.net/0.16.11/zxing.net.0.16.11.nupkg' '7D39234D668E558B3D374D18116ED57021D7C0DF482801F1E1DB4F1DB9314EC3'
try {
    [IO.Compression.ZipFileExtensions]::ExtractToFile($pack.GetEntry('lib/net48/zxing.dll'),(Join-Path $here 'zxing.dll'),$true)
} finally {$pack.Dispose()}
