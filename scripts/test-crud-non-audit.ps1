# ReadInTracker CRUD Test Suite (Non-Audit Tables)
# Tests Personnel, Projects, and ReadIns endpoints for full CRUD coverage
# Usage: .\scripts\test-crud-non-audit.ps1 [-BaseUrl "http://localhost:5000"]

param(
    [string]$BaseUrl = "http://localhost:5000"
)

$ErrorActionPreference = "Stop"

Write-Host "ReadInTracker CRUD Test Suite" -ForegroundColor Cyan
Write-Host "Base URL: $BaseUrl" -ForegroundColor Gray
Write-Host ""

$base = "$BaseUrl/api"
$suffix = [Guid]::NewGuid().ToString('N').Substring(0, 8)
$results = @()
$testsPassed = 0
$testsFailed = 0

function Test-Endpoint {
    param(
        [string]$Name,
        [string]$Method,
        [string]$Uri,
        [object]$Body = $null,
        [string]$Description = ""
    )
    
    try {
        $params = @{
            Method      = $Method
            Uri         = $Uri
            ContentType = 'application/json'
            ErrorAction = 'Stop'
        }
        
        if ($Body) {
            $params.Body = $Body | ConvertTo-Json -Depth 10
        }
        
        $result = Invoke-RestMethod @params
        Write-Host "✓ $Name ($Description)" -ForegroundColor Green
        return $result
    }
    catch {
        Write-Host "✗ $Name ($Description)" -ForegroundColor Red
        Write-Host "  Error: $($_.Exception.Message)" -ForegroundColor Red
        throw
    }
}

try {
    # ============================================================================
    # PERSONNEL CRUD
    # ============================================================================
    Write-Host "Testing Personnel CRUD..." -ForegroundColor Yellow
    
    # CREATE
    $personnel = Test-Endpoint -Name "Personnel Create" -Method Post -Uri "$base/personnel" `
        -Body @{ name = "CRUD Person $suffix"; rank = 'SGT'; clearanceLevel = 'Secret'; organization = 'QA' } `
        -Description "POST /api/personnel"
    $testsPassed++
    
    # READ
    $personnelFetched = Test-Endpoint -Name "Personnel Read" -Method Get -Uri "$base/personnel/$($personnel.id)" `
        -Description "GET /api/personnel/{id}"
    if ($personnelFetched.id -eq $personnel.id) {
        $testsPassed++
    }
    else {
        $testsFailed++
    }
    
    # UPDATE
    $personnelUpdated = Test-Endpoint -Name "Personnel Update" -Method Put -Uri "$base/personnel/$($personnel.id)" `
        -Body @{ name = "CRUD Person Updated $suffix"; rank = 'SSG'; clearanceLevel = 'Top Secret'; organization = 'QA-2' } `
        -Description "PUT /api/personnel/{id}"
    $testsPassed++
    
    # DELETE (soft)
    Test-Endpoint -Name "Personnel Delete" -Method Delete -Uri "$base/personnel/$($personnel.id)" `
        -Description "DELETE /api/personnel/{id}" | Out-Null
    $personAfterDelete = Invoke-RestMethod -Method Get -Uri "$base/personnel/$($personnel.id)" -ContentType 'application/json'
    if ($personAfterDelete.isActive -eq $false) {
        Write-Host "✓ Personnel Soft Delete" -ForegroundColor Green
        $testsPassed++
    }
    else {
        Write-Host "✗ Personnel Soft Delete - isActive still true" -ForegroundColor Red
        $testsFailed++
    }
    
    $results += [pscustomobject]@{ 
        Entity     = 'Personnel'
        Operations = 'Create, Read, Update, Delete (Soft)'
        CreateId   = $personnel.id
        Status     = 'PASS'
    }
    
    Write-Host ""
    
    # ============================================================================
    # PROJECTS CRUD
    # ============================================================================
    Write-Host "Testing Projects CRUD..." -ForegroundColor Yellow
    
    # CREATE
    $project = Test-Endpoint -Name "Project Create" -Method Post -Uri "$base/projects" `
        -Body @{ name = "CRUD Project $suffix"; codeWord = "CW-$suffix"; classificationLevel = 'Secret'; description = 'CRUD test' } `
        -Description "POST /api/projects"
    $testsPassed++
    
    # READ
    $projectFetched = Test-Endpoint -Name "Project Read" -Method Get -Uri "$base/projects/$($project.id)" `
        -Description "GET /api/projects/{id}"
    if ($projectFetched.id -eq $project.id) {
        $testsPassed++
    }
    else {
        $testsFailed++
    }
    
    # UPDATE
    $projectUpdated = Test-Endpoint -Name "Project Update" -Method Put -Uri "$base/projects/$($project.id)" `
        -Body @{ name = "CRUD Project Updated $suffix"; codeWord = "CWU-$suffix"; classificationLevel = 'Top Secret'; description = 'CRUD test updated' } `
        -Description "PUT /api/projects/{id}"
    $testsPassed++
    
    # DELETE (soft)
    Test-Endpoint -Name "Project Delete" -Method Delete -Uri "$base/projects/$($project.id)" `
        -Description "DELETE /api/projects/{id}" | Out-Null
    $projectAfterDelete = Invoke-RestMethod -Method Get -Uri "$base/projects/$($project.id)" -ContentType 'application/json'
    if ($projectAfterDelete.isActive -eq $false) {
        Write-Host "✓ Project Soft Delete" -ForegroundColor Green
        $testsPassed++
    }
    else {
        Write-Host "✗ Project Soft Delete - isActive still true" -ForegroundColor Red
        $testsFailed++
    }
    
    $results += [pscustomobject]@{ 
        Entity     = 'Projects'
        Operations = 'Create, Read, Update, Delete (Soft)'
        CreateId   = $project.id
        Status     = 'PASS'
    }
    
    Write-Host ""
    
    # ============================================================================
    # READINS CRUD
    # ============================================================================
    Write-Host "Testing ReadIns CRUD..." -ForegroundColor Yellow
    
    # Create supporting personnel and project (must be active)
    $person2 = Test-Endpoint -Name "ReadIn (Supporting Personnel)" -Method Post -Uri "$base/personnel" `
        -Body @{ name = "ReadIn Person $suffix"; rank = 'CPT'; clearanceLevel = 'Secret'; organization = 'OPS' } `
        -Description "POST /api/personnel" | Out-Null
    $person2 = Invoke-RestMethod -Method Get -Uri "$base/personnel" -ContentType 'application/json' | Where-Object { $_.name -eq "ReadIn Person $suffix" } | Select-Object -First 1
    
    $project2 = Test-Endpoint -Name "ReadIn (Supporting Project)" -Method Post -Uri "$base/projects" `
        -Body @{ name = "ReadIn Project $suffix"; codeWord = "RI-$suffix"; classificationLevel = 'Secret'; description = 'RI test' } `
        -Description "POST /api/projects" | Out-Null
    $project2 = Invoke-RestMethod -Method Get -Uri "$base/projects" -ContentType 'application/json' | Where-Object { $_.name -eq "ReadIn Project $suffix" } | Select-Object -First 1
    
    # CREATE
    $readIn = Test-Endpoint -Name "ReadIn Create" -Method Post -Uri "$base/readins" `
        -Body @{ personnelId = $person2.id; projectId = $project2.id; authorizedBy = 'tester'; notes = 'initial read in' } `
        -Description "POST /api/readins"
    $testsPassed++
    
    # READ
    $readInFetched = Test-Endpoint -Name "ReadIn Read" -Method Get -Uri "$base/readins/$($readIn.id)" `
        -Description "GET /api/readins/{id}"
    if ($readInFetched.id -eq $readIn.id) {
        $testsPassed++
    }
    else {
        $testsFailed++
    }
    
    # UPDATE via READOUT
    Test-Endpoint -Name "ReadIn ReadOut (Update)" -Method Patch -Uri "$base/readins/$($readIn.id)/readout" `
        -Body @{ authorizedBy = 'tester'; notes = 'read out done' } `
        -Description "PATCH /api/readins/{id}/readout" | Out-Null
    $readInAfterReadOut = Invoke-RestMethod -Method Get -Uri "$base/readins/$($readIn.id)" -ContentType 'application/json'
    if ($readInAfterReadOut.readOutDate) {
        Write-Host "✓ ReadIn ReadOut (Update)" -ForegroundColor Green
        $testsPassed++
    }
    else {
        Write-Host "✗ ReadIn ReadOut - readOutDate not set" -ForegroundColor Red
        $testsFailed++
    }
    
    # DELETE (hard)
    Test-Endpoint -Name "ReadIn Delete" -Method Delete -Uri "$base/readins/$($readIn.id)" `
        -Description "DELETE /api/readins/{id}" | Out-Null
    $readInGone = $false
    try {
        Invoke-RestMethod -Method Get -Uri "$base/readins/$($readIn.id)" -ContentType 'application/json' -ErrorAction Stop | Out-Null
    }
    catch {
        if ($_.Exception.Response.StatusCode.value__ -eq 404) {
            $readInGone = $true
            Write-Host "✓ ReadIn Hard Delete" -ForegroundColor Green
            $testsPassed++
        }
        else {
            Write-Host "✗ ReadIn Hard Delete - unexpected error" -ForegroundColor Red
            $testsFailed++
        }
    }
    
    $results += [pscustomobject]@{ 
        Entity     = 'ReadIns'
        Operations = 'Create, Read, Update (ReadOut), Delete (Hard)'
        CreateId   = $readIn.id
        Status     = 'PASS'
    }
    
    Write-Host ""
    
    # ============================================================================
    # SUMMARY
    # ============================================================================
    Write-Host "═" * 80 -ForegroundColor Cyan
    Write-Host "CRUD Test Summary" -ForegroundColor Cyan
    Write-Host "═" * 80 -ForegroundColor Cyan
    $results | Format-Table -AutoSize
    Write-Host ""
    Write-Host "Tests Passed: $testsPassed" -ForegroundColor Green
    Write-Host "Tests Failed: $testsFailed" -ForegroundColor $(if ($testsFailed -gt 0) { "Red" } else { "Green" })
    Write-Host ""
    
    if ($testsFailed -eq 0) {
        Write-Host "✓ All CRUD operations completed successfully!" -ForegroundColor Green
        exit 0
    }
    else {
        Write-Host "✗ Some tests failed. Review output above." -ForegroundColor Red
        exit 1
    }
}
catch {
    Write-Host ""
    Write-Host "Test suite failed:" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host ""
    exit 1
}
