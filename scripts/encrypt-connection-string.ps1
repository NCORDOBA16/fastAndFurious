# Genera CONNECTIONSTRING_AES_KEY y CONNECTIONSTRING_CIPHERTEXT (AES-256-GCM).
# Ejecutar desde la raíz del repo o desde backend/.
param(
    [string]$Plaintext,
    [string]$Key,
    [switch]$GenerateKey
)

$ErrorActionPreference = "Stop"
$backend = Join-Path $PSScriptRoot "..\backend" | Resolve-Path
Push-Location $backend
try {
    $project = "tools/EncryptConnectionString"
    if ($GenerateKey) {
        dotnet run --project $project -- --generate-key
        exit $LASTEXITCODE
    }

    if ([string]::IsNullOrWhiteSpace($Plaintext)) {
        Write-Error "Indique -Plaintext con la cadena SQL, o use -GenerateKey."
    }

    $dotnetArgs = @("run", "--project", $project, "--", "--plaintext", $Plaintext)
    if (-not [string]::IsNullOrWhiteSpace($Key)) {
        $dotnetArgs += @("--key", $Key)
    }

    & dotnet @dotnetArgs
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
