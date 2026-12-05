# Start-Demo.ps1
# Launches CRM_Revcare against the disposable demo databases (RevCare_Demo_Master + RevCare_Demo_TenantA).
# Does NOT touch the protected operational databases (RevCare_PlatformMaster, DB_MasterCrm).
# Usage: .\Start-Demo.ps1 [-Port 5197]

param([int]$Port = 5197)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot

$backend = $null
$prev = @{
    ASPNETCORE_ENVIRONMENT = $env:ASPNETCORE_ENVIRONMENT
    REVCARE_ENVIRONMENT    = $env:REVCARE_ENVIRONMENT
    REVCARE_API_BASE_URL   = $env:REVCARE_API_BASE_URL
    REVCARE_CRM_ONLY       = $env:REVCARE_CRM_MODULES_ONLY
    CS_Master              = $env:ConnectionStrings__PlatformMaster
    CS_TenantA             = $env:ConnectionStrings__TenantA
    CS_TenantB             = $env:ConnectionStrings__TenantB
    CS_TenantC             = $env:ConnectionStrings__TenantC
}

try {
    if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) {
        throw "Port $Port is already in use. Close the existing session or choose another -Port."
    }

    Write-Host "Building backend (Release)..." -ForegroundColor Cyan
    dotnet build CRM.api -c Release --disable-build-servers -m:1
    if ($LASTEXITCODE -ne 0) { throw 'Backend build failed.' }

    Write-Host "Building desktop (Release)..." -ForegroundColor Cyan
    dotnet build CRM_Revcare -c Release --disable-build-servers -m:1
    if ($LASTEXITCODE -ne 0) { throw 'Desktop build failed.' }

    # Point backend at demo databases via env vars (highest ASP.NET Core config priority, overrides UserSecrets)
    $localDb = 'Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=30'
    $env:ASPNETCORE_ENVIRONMENT              = 'Development'
    $env:REVCARE_API_BASE_URL                = "http://127.0.0.1:$Port"
    $env:REVCARE_CRM_MODULES_ONLY            = 'true'
    $env:ConnectionStrings__PlatformMaster   = "$localDb;Database=RevCare_Demo_Master"
    $env:ConnectionStrings__TenantA          = "$localDb;Database=RevCare_Demo_TenantA"
    # Clear TenantB/TenantC so only Tenant A demo is active (prevents accidental cross-tenant routing)
    $env:ConnectionStrings__TenantB          = ''
    $env:ConnectionStrings__TenantC          = ''

    $logDirectory = Join-Path $env:LOCALAPPDATA 'RevCareAutoHub\logs'
    [IO.Directory]::CreateDirectory($logDirectory) | Out-Null
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'

    Write-Host "Starting API on port $Port (demo databases)..." -ForegroundColor Cyan
    # Env vars set above are inherited by the child process (highest ASP.NET Core config priority)
    $backend = Start-Process `
        -FilePath    (Join-Path $PSScriptRoot 'CRM.api\bin\Release\net10.0\CRM.api.exe') `
        -ArgumentList @('--urls', $env:REVCARE_API_BASE_URL) `
        -WorkingDirectory (Join-Path $PSScriptRoot 'CRM.api') `
        -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $logDirectory "$stamp-demo-api.log") `
        -RedirectStandardError  (Join-Path $logDirectory "$stamp-demo-api-error.log")

    $ready = $false
    Write-Host "Waiting for backend health check..." -ForegroundColor Cyan
    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        if ($backend.HasExited) {
            $errLog = Join-Path $logDirectory "$stamp-demo-api-error.log"
            Write-Host (Get-Content $errLog -Raw -ErrorAction SilentlyContinue) -ForegroundColor Red
            throw "Backend stopped unexpectedly. See $logDirectory."
        }
        try {
            $health = Invoke-RestMethod -Uri ($env:REVCARE_API_BASE_URL + '/health') -TimeoutSec 2
            if ($health.status -eq 'running') { $ready = $true; break }
        } catch { Start-Sleep -Milliseconds 500 }
    }
    if (!$ready) {
        throw "Backend did not become ready within 20s. Check $logDirectory for details."
    }

    Write-Host "Backend ready. Launching CRM desktop..." -ForegroundColor Green
    Write-Host ""
    Write-Host "  Username: owner          Password: LocalDev!Owner2026  (OwnerManager)" -ForegroundColor Yellow
    Write-Host "  Username: advisor        Password: LocalDev!Staff2026  (ServiceAdvisor)" -ForegroundColor Yellow
    Write-Host "  Username: leadmechanic   Password: LocalDev!Staff2026  (LeadMechanic)" -ForegroundColor Yellow
    Write-Host "  Username: mechanic       Password: LocalDev!Staff2026  (AutomotiveMechanic)" -ForegroundColor Yellow
    Write-Host "  Username: detailer       Password: LocalDev!Staff2026  (DetailingTechnician)" -ForegroundColor Yellow
    Write-Host ""

    Start-Process `
        -FilePath     (Join-Path $PSScriptRoot 'CRM_Revcare\bin\Release\net10.0-windows\CRM_Revcare.exe') `
        -ArgumentList '--tenant' `
        -WorkingDirectory $PSScriptRoot `
        -WindowStyle Normal -Wait

} finally {
    if ($backend -and !$backend.HasExited) {
        Write-Host "Stopping backend..." -ForegroundColor Cyan
        Stop-Process -Id $backend.Id
    }
    # Restore previous environment
    $env:ASPNETCORE_ENVIRONMENT             = $prev.ASPNETCORE_ENVIRONMENT
    $env:REVCARE_ENVIRONMENT                = $prev.REVCARE_ENVIRONMENT
    $env:REVCARE_API_BASE_URL               = $prev.REVCARE_API_BASE_URL
    $env:REVCARE_CRM_MODULES_ONLY           = $prev.REVCARE_CRM_ONLY
    $env:ConnectionStrings__PlatformMaster  = $prev.CS_Master
    $env:ConnectionStrings__TenantA         = $prev.CS_TenantA
    $env:ConnectionStrings__TenantB         = $prev.CS_TenantB
    $env:ConnectionStrings__TenantC         = $prev.CS_TenantC
    Pop-Location
}
