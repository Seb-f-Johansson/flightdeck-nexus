param([string]$SimConnectManagedPath)
$ErrorActionPreference='Stop'
if(-not $SimConnectManagedPath){$candidates=@("$env:MSFS_SDK\SimConnect SDK\lib\managed\Microsoft.FlightSimulator.SimConnect.dll","$env:ProgramFiles\Microsoft Flight Simulator SDK\SimConnect SDK\lib\managed\Microsoft.FlightSimulator.SimConnect.dll");$SimConnectManagedPath=$candidates|Where-Object{$_ -and (Test-Path -LiteralPath $_)}|Select-Object -First 1}
if(-not $SimConnectManagedPath){throw 'Microsoft.FlightSimulator.SimConnect.dll was not found. Install the MSFS SDK or pass -SimConnectManagedPath.'}
$dotnet=(Get-Command dotnet -ErrorAction SilentlyContinue).Source
if(-not $dotnet){throw 'The .NET 8 SDK is required to build the companion.'}
& $dotnet publish "$PSScriptRoot\FlightdeckNexus.Companion.csproj" -c Release -r win-x64 --self-contained false -p:SimConnectManagedPath="$SimConnectManagedPath" -o "$PSScriptRoot\publish"
if($LASTEXITCODE -ne 0){throw "Companion build failed with exit code $LASTEXITCODE"}
$native=Join-Path (Split-Path $SimConnectManagedPath) 'SimConnect.dll';if(Test-Path -LiteralPath $native){Copy-Item -LiteralPath $native -Destination "$PSScriptRoot\publish\SimConnect.dll" -Force}
Write-Host "Companion built at $PSScriptRoot\publish\FlightdeckNexus.Companion.exe"
