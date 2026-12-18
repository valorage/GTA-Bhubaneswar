$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'UnityProject'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe'
$tempProject = Join-Path $env:TEMP 'GTA-Bhubaneswar-WebGL-Project'
$output = Join-Path $root 'server\src\main\resources\static\unity'
$classesStatic = Join-Path $root 'server\target\classes\static'
$log = Join-Path $env:TEMP 'GTA-Bhubaneswar-WebGL-build.log'

if (-not (Test-Path $unity)) { throw "Unity Editor not found at: $unity" }
foreach ($folder in @('Assets', 'Packages', 'ProjectSettings')) {
    if (-not (Test-Path (Join-Path $project $folder))) { throw "Missing Unity project folder: $folder" }
}

# Build from a disposable copy because the installed Unity 6 editor is newer than this
# project's Unity 2022.3 version; preserve its Library so subsequent builds are incremental.
New-Item $tempProject -ItemType Directory -Force | Out-Null
foreach ($folder in @('Assets', 'Packages', 'ProjectSettings')) {
    & robocopy (Join-Path $project $folder) (Join-Path $tempProject $folder) /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Could not sync Unity project folder: $folder (robocopy exit $LASTEXITCODE)" }
}

if (Test-Path $output) { Remove-Item $output -Recurse -Force }
New-Item $output -ItemType Directory -Force | Out-Null
$oldOutput = $env:GTA_WEBGL_OUTPUT
try {
    $env:GTA_WEBGL_OUTPUT = $output
    $arguments = "-batchmode -nographics -quit -projectPath `"$tempProject`" -executeMethod BuildWebGL.Run -logFile `"$log`""
    $unityProcess = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru
    if ($unityProcess.ExitCode -ne 0) { throw "Unity WebGL build failed (exit $($unityProcess.ExitCode)). See $log" }
} finally {
    $env:GTA_WEBGL_OUTPUT = $oldOutput
}

if (-not (Test-Path (Join-Path $output 'index.html'))) { throw "Unity did not create $output\index.html. See $log" }
New-Item $classesStatic -ItemType Directory -Force | Out-Null
Copy-Item (Join-Path $root 'server\src\main\resources\static\index.html') $classesStatic -Force
Copy-Item (Join-Path $root 'server\src\main\resources\static\demo.html') $classesStatic -Force
$classesUnity = Join-Path $classesStatic 'unity'
if (Test-Path $classesUnity) { Remove-Item $classesUnity -Recurse -Force }
Copy-Item $output $classesUnity -Recurse
Write-Host "WebGL build installed. Open http://localhost:8080/ (Unity log: $log)"



