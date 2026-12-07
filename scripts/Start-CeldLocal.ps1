$project = Join-Path $PSScriptRoot '..\server\CELD.Api\CELD.Api.csproj'
$passwordKeys = @(
    'CELD_SEED_STUDENT1_PASSWORD',
    'CELD_SEED_STUDENT2_PASSWORD',
    'CELD_SEED_STAFF_PASSWORD'
)
$previousValues = @{}
$exitCode = 0
$connectionStringKey = 'ConnectionStrings__Celd'
$previousConnectionString = [Environment]::GetEnvironmentVariable(
    $connectionStringKey,
    'Process')

try {
    $configuredConnectionString = [Environment]::GetEnvironmentVariable(
        $connectionStringKey,
        'Process')

    if ([string]::IsNullOrWhiteSpace($configuredConnectionString)) {
        $localDb = Get-Command sqllocaldb.exe -ErrorAction SilentlyContinue
        $sqlExpress = Get-Service -Name 'MSSQL$SQLEXPRESS' -ErrorAction SilentlyContinue

        if ($null -eq $localDb -and $null -ne $sqlExpress -and $sqlExpress.Status -eq 'Running') {
            [Environment]::SetEnvironmentVariable(
                $connectionStringKey,
                'Server=.\SQLEXPRESS;Database=CELD;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True',
                'Process')
            Write-Host 'SQL Server LocalDB was not found; using SQL Server Express (.\\SQLEXPRESS).' -ForegroundColor Yellow
        }
    }

    foreach ($key in $passwordKeys) {
        $previousValues[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
        $secret = Read-Host "Set $key (minimum 6 characters)" -AsSecureString
        if ($secret.Length -lt 6) {
            throw "$key must contain at least 6 characters."
        }

        $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
        try {
            $value = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
            [Environment]::SetEnvironmentVariable($key, $value, 'Process')
        }
        finally {
            [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
        }
    }

    & dotnet run --project $project
    $exitCode = $LASTEXITCODE
}
finally {
    [Environment]::SetEnvironmentVariable(
        $connectionStringKey,
        $previousConnectionString,
        'Process')

    foreach ($key in $passwordKeys) {
        [Environment]::SetEnvironmentVariable($key, $previousValues[$key], 'Process')
    }
}

exit $exitCode
