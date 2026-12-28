param([switch]$Full,[switch]$Pets,[switch]$Toys,[switch]$Bay,[switch]$Layers,[switch]$BuildOnly,[switch]$Workshop)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    & "$PSScriptRoot\组件.ps1"
    $runtime="$env:WINDIR\System32\WinMetadata"
    $workshopFiles=@(Get-ChildItem -Path 'outputs\Workshop*.cs' -File | ForEach-Object {$_.FullName})
    $links=@('/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Runtime.dll','/r:work\workshop\zxing.dll','/resource:work\workshop\zxing.dll,zxing.dll','/resource:outputs\ZXing-LICENSE.txt,ZXing-LICENSE.txt')
    $links+=@('Media','Foundation','Graphics','Globalization','Storage' | ForEach-Object {"/r:$runtime\Windows.$_.winmd"})
    function Build-MolingBinary([string]$Name, [switch]$LayerTest, [string]$Directory='work') {
        $extra=if ($LayerTest) { @('/main:LayerChecks','outputs\LayerChecks.cs') } else { @() }
        & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize /target:winexe /win32icon:outputs\Moling.ico "/out:$Directory\$Name.exe" @extra @links @workshopFiles /r:System.Web.Extensions.dll /resource:outputs/Spring/Village.png,Village.png /resource:outputs/Spring/Field.png,Field.png /resource:outputs/Spring/Pond.png,Pond.png /resource:outputs/Spring/Paper.png,Paper.png /resource:outputs/Spring/Monument.png,Monument.png outputs\Moling.cs outputs\TrayMenu.cs outputs\Layering.cs outputs\Society.cs outputs\Islands.cs outputs\Checks.cs outputs\InkWorks.cs outputs\Meadow.cs outputs\Pulse.cs outputs\Bottles.cs outputs\Community.cs outputs\Terrarium.cs outputs\SocietyChecks.cs outputs\Engine.cs outputs\Town.cs outputs\Practice.cs outputs\Observer.cs outputs\History.cs outputs\Bloom.cs outputs\Companion.cs outputs\SmallTalk.cs outputs\Album.cs outputs\Signature.cs outputs\Tales.cs outputs\PetStage.cs outputs\PetChecks.cs outputs\Toys.cs outputs\ToyArt.cs outputs\ToyGames.cs outputs\ToyRoom.cs outputs\ToyChecks.cs outputs\Pocket.cs outputs\Keepsakes.cs outputs\Bay.cs outputs\BayArt.cs outputs\BayWater.cs outputs\BayWindow.cs outputs\BayTank.cs outputs\BayChecks.cs /resource:outputs/Spring/Stationery.png,Stationery.png /r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" /r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll" /r:System.Xaml.dll
        if ($LASTEXITCODE) {throw '编译失败'}
    }
    if ($BuildOnly) {
        New-Item -ItemType Directory -Path build -Force | Out-Null
        Build-MolingBinary Moling -Directory build
        Get-Item -LiteralPath 'build\Moling.exe'
        return
    }
    New-Item -ItemType Directory -Path work -Force | Out-Null
    Build-MolingBinary MolingCheck
    if ($Workshop -or $Full) {
        Set-Content work\workshop.txt 'RUNNING'
        $process=Start-Process .\work\MolingCheck.exe -WindowStyle Hidden -ArgumentList workshopcheck -Wait -PassThru
        $result=Get-Content work\workshop.txt -Raw -Encoding UTF8
        $result
        if ($process.ExitCode -ne 0 -or $result -notmatch 'PASS\s*$') {throw '墨灵工坊验证未通过'}
        if ($Workshop -and !$Full) {return}
    }
    if ($Layers -or $Full) {
        Build-MolingBinary MolingLayerTest -LayerTest
        Set-Content work\layers.txt 'RUNNING'
        $process=Start-Process .\work\MolingLayerTest.exe -WindowStyle Hidden -Wait -PassThru
        $result=Get-Content work\layers.txt -Raw -Encoding UTF8
        $result
        if ($process.ExitCode -ne 0 -or $result -notmatch 'PASS\s*$') {throw '桌面窗口分层验证未通过'}
        if ($Layers -and !$Full) {return}
    }
    if ($Bay -or $Full) {
        Set-Content work\bay.txt 'RUNNING'
        $process=Start-Process .\work\MolingCheck.exe -WindowStyle Hidden -ArgumentList baycheck -Wait -PassThru
        $result=Get-Content work\bay.txt -Raw -Encoding UTF8
        $result
        if ($process.ExitCode -ne 0 -or $result -notmatch 'PASS\s*$') {throw '钓鱼和收藏验证未通过'}
        if ($Bay -and !$Full) {return}
    }
    if ($Toys -or $Full) {
        Set-Content work\toys.txt 'RUNNING'
        $process=Start-Process .\work\MolingCheck.exe -WindowStyle Hidden -ArgumentList toycheck -Wait -PassThru
        $result=Get-Content work\toys.txt -Raw -Encoding UTF8
        $result
        if ($process.ExitCode -ne 0 -or $result -notmatch 'PASS\s*$') {throw '玩具盒验证未通过'}
        if ($Toys -and !$Full) {return}
    }
    if ($Pets -or $Full) {
        Set-Content work\petchecks.txt 'RUNNING'
        Start-Process .\work\MolingCheck.exe -WindowStyle Hidden -ArgumentList petcheck -Wait
        $result=Get-Content work\petchecks.txt -Raw -Encoding UTF8
        $result
        if ($result -notmatch '^PASS\s*$') {throw '桌宠验证未通过'}
        if (!$Full) {return}
    }
    Set-Content work\test.txt 'RUNNING'
    Start-Process .\work\MolingCheck.exe -WindowStyle Hidden -ArgumentList test -Wait
    $result=Get-Content work\test.txt -Raw -Encoding UTF8
    $result
    if ($result -notmatch ' PASS\s*$') {throw '验证未通过'}
    Get-Content work\frames.csv
    if ($Full) {
        foreach ($run in @('stress','marathon','crowd')) {
            $report="work\$run.txt"
            Set-Content -LiteralPath $report 'RUNNING'
            $mode=if ($run -eq 'crowd') {'crowd verify'} else {$run}
            $process=Start-Process .\work\MolingCheck.exe -WindowStyle Hidden -ArgumentList $mode -Wait -PassThru
            $output=Get-Content -LiteralPath $report -Raw -Encoding UTF8
            $output
            if ($process.ExitCode -ne 0 -or $output -notmatch 'PASS\s*$') {throw "$run 验证未通过"}
        }
    }
} finally {Pop-Location}
