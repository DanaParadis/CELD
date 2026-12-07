[CmdletBinding()]
param(
    [string]$ResourceGroup = 'celd-prod',
    [string]$ContainerApp = 'celd851927'
)

$ErrorActionPreference = 'Stop'
$secretName = 'celd-bootstrap-token'
$environmentVariableName = 'CELD_BOOTSTRAP_TOKEN'
$secretCreated = $false
$environmentConfigured = $false
$operationError = $null
$cleanupErrors = @()
$passwords = @()
$token = $null

function ConvertTo-PlainText {
    param([Security.SecureString]$SecureValue)

    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($SecureValue)
    try {
        [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }
}

function Invoke-AzCli {
    param(
        [string[]]$Arguments,
        [string]$Operation
    )

    & az @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Azure CLI failed to $Operation (exit code $LASTEXITCODE)."
    }
}

try {
    $accountId = (& az account show --query id --output tsv)
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($accountId)) {
        throw 'Sign in to the correct Azure subscription with az login first.'
    }

    $securePasswords = @(
        (Read-Host 'Password for student1 (12-128 characters)' -AsSecureString),
        (Read-Host 'Password for student2 (12-128 characters)' -AsSecureString),
        (Read-Host 'Password for staff1 (12-128 characters)' -AsSecureString)
    )
    if ($securePasswords | Where-Object { $_.Length -lt 12 -or $_.Length -gt 128 }) {
        throw 'Each account password must be between 12 and 128 characters.'
    }

    $passwords = @($securePasswords | ForEach-Object { ConvertTo-PlainText $_ })
    if (@($passwords | Select-Object -Unique).Count -ne 3) {
        throw 'Use a different password for each account.'
    }

    $tokenBytes = New-Object byte[] 32
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $random.GetBytes($tokenBytes)
        $token = [Convert]::ToBase64String($tokenBytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
    }
    finally {
        [Array]::Clear($tokenBytes, 0, $tokenBytes.Length)
        $random.Dispose()
    }

    Invoke-AzCli -Arguments @(
        'containerapp', 'secret', 'set',
        '--name', $ContainerApp,
        '--resource-group', $ResourceGroup,
        '--secrets', "$secretName=$token",
        '--output', 'none'
    ) -Operation 'set the temporary bootstrap secret'
    $secretCreated = $true

    Invoke-AzCli -Arguments @(
        'containerapp', 'update',
        '--name', $ContainerApp,
        '--resource-group', $ResourceGroup,
        '--set-env-vars', "$environmentVariableName=secretref:$secretName",
        '--output', 'none'
    ) -Operation 'enable the temporary bootstrap setting'
    $environmentConfigured = $true

    $revisionReady = $false
    for ($attempt = 0; $attempt -lt 24; $attempt++) {
        $latestRevisionName = (& az containerapp show `
            --name $ContainerApp `
            --resource-group $ResourceGroup `
            --query 'properties.latestRevisionName' `
            --output tsv)
        if ($LASTEXITCODE -ne 0) {
            throw 'Could not check the Container App revision status.'
        }

        $revisionsJson = (& az containerapp revision list `
            --name $ContainerApp `
            --resource-group $ResourceGroup `
            --output json)
        if ($LASTEXITCODE -ne 0) {
            throw 'Could not list the Container App revisions.'
        }

        $latestRevision = $revisionsJson |
            ConvertFrom-Json |
            Where-Object { $_.name -eq $latestRevisionName } |
            Select-Object -First 1
        if ($null -ne $latestRevision -and $latestRevision.properties.active -eq $true -and $latestRevision.properties.provisioningState -eq 'Provisioned' -and $latestRevision.properties.runningState -eq 'Running' -and $latestRevision.properties.healthState -eq 'Healthy') {
            $revisionReady = $true
            break
        }

        Start-Sleep -Seconds 5
    }

    if (-not $revisionReady) {
        throw 'The updated Container App revision did not become ready within two minutes.'
    }

    $hostName = (& az containerapp show `
        --name $ContainerApp `
        --resource-group $ResourceGroup `
        --query 'properties.configuration.ingress.fqdn' `
        --output tsv)
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($hostName)) {
        throw 'Could not determine the Container App HTTPS address.'
    }

    $body = @{
        student1Password = $passwords[0]
        student2Password = $passwords[1]
        staffPassword = $passwords[2]
    } | ConvertTo-Json -Compress
    $result = Invoke-RestMethod `
        -Uri "https://$($hostName.Trim())/api/bootstrap/demo" `
        -Method Post `
        -Headers @{ 'X-CELD-BOOTSTRAP-TOKEN' = $token } `
        -ContentType 'application/json' `
        -Body $body

    Write-Output "Created $($result.accountsCreated) accounts and $($result.equipmentCreated) equipment items."
    Write-Output "Sign in at https://$($hostName.Trim()) using student1, student2, or staff1 and the password you entered."
}
catch {
    $operationError = $_.Exception
}
finally {
    if ($environmentConfigured) {
        & az containerapp update `
            --name $ContainerApp `
            --resource-group $ResourceGroup `
            --remove-env-vars $environmentVariableName `
            --output none
        if ($LASTEXITCODE -ne 0) {
            $cleanupErrors += 'Could not remove the temporary bootstrap app setting.'
        }
    }

    if ($secretCreated) {
        & az containerapp secret remove `
            --name $ContainerApp `
            --resource-group $ResourceGroup `
            --secret-names $secretName `
            --output none
        if ($LASTEXITCODE -ne 0) {
            $cleanupErrors += 'Could not remove the temporary bootstrap secret.'
        }
    }

    $token = $null
    $passwords = @()
}

if ($cleanupErrors.Count -gt 0) {
    $cleanupMessage = $cleanupErrors -join ' '
    if ($null -ne $operationError) {
        throw "$($operationError.Message) $cleanupMessage"
    }

    throw $cleanupMessage
}

if ($null -ne $operationError) {
    throw $operationError
}
