# Builds the program into the plugin's bin folder.
$ErrorActionPreference = 'Stop'
dotnet build "$PSScriptRoot\src\FingerprintApproval.csproj" -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
New-Item -ItemType Directory -Force "$PSScriptRoot\bin" | Out-Null
Copy-Item "$PSScriptRoot\src\bin\Release\net48\*" "$PSScriptRoot\bin" -Recurse -Force
