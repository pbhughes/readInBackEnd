# ReadInTracker Test Data Generator
# Creates 100 projects, 50 personnel, and random read-ins (max 10 per person)
# Usage: .\scripts\generate-test-data.ps1 [-BaseUrl "http://localhost:5000"]

param(
    [string]$BaseUrl = "http://localhost:5000"
)

$ErrorActionPreference = "Stop"

Write-Host "ReadInTracker Test Data Generator" -ForegroundColor Cyan
Write-Host "Base URL: $BaseUrl" -ForegroundColor Gray
Write-Host ""

$base = "$BaseUrl/api"
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"

# Configuration
$projectCount = 100
$personnelCount = 50
$maxReadInsPerPerson = 10

# Arrays to store created IDs
$projectIds = @()
$personnelIds = @()
$readInCount = 0

Write-Host "═" * 80 -ForegroundColor Cyan
Write-Host "Phase 1: Creating $projectCount Projects" -ForegroundColor Cyan
Write-Host "═" * 80 -ForegroundColor Cyan

for ($i = 1; $i -le $projectCount; $i++) {
    try {
        $codeWord = "PRJ-{0:D4}" -f $i
        $projectBody = @{
            name                = "Test Project $i ($timestamp)"
            codeWord            = $codeWord
            classificationLevel = @('Unclassified', 'Confidential', 'Secret', 'Top Secret')[(Get-Random -Minimum 0 -Maximum 4)]
            description         = "Auto-generated test project #$i"
        } | ConvertTo-Json
        
        $project = Invoke-RestMethod -Method Post -Uri "$base/projects" `
            -ContentType 'application/json' -Body $projectBody -ErrorAction Stop
        
        $projectIds += $project.id
        
        if ($i % 10 -eq 0) {
            Write-Host "✓ Created $i/$projectCount projects" -ForegroundColor Green
        }
    }
    catch {
        Write-Host "✗ Failed to create project $i : $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Host "✓ Created $($projectIds.Count) projects total" -ForegroundColor Green
Write-Host ""

Write-Host "═" * 80 -ForegroundColor Cyan
Write-Host "Phase 2: Creating $personnelCount Personnel" -ForegroundColor Cyan
Write-Host "═" * 80 -ForegroundColor Cyan

$ranks = @('PVT', 'CPL', 'SGT', 'SSG', 'SFC', 'MSG', 'LT', 'CPT', 'MAJ', 'COL')
$clearanceLevels = @('Confidential', 'Secret', 'Top Secret')
$orgs = @('HQ', 'Alpha', 'Bravo', 'Charlie', 'Delta', 'Echo', 'Foxtrot', 'Golf', 'Hotel')
$countryCodes = @('US', 'UK', 'CA', 'AU', 'DE', 'FR', 'JP', 'KR')

for ($i = 1; $i -le $personnelCount; $i++) {
    try {
        $country = $countryCodes[(Get-Random -Minimum 0 -Maximum $countryCodes.Count)]
        $personBody = @{
            name         = "Personnel Name $i ($timestamp)"
            rank         = $ranks[(Get-Random -Minimum 0 -Maximum $ranks.Count)]
            clearanceLevel = $clearanceLevels[(Get-Random -Minimum 0 -Maximum $clearanceLevels.Count)]
            organization = $orgs[(Get-Random -Minimum 0 -Maximum $orgs.Count)]
            emailAddress = "personnel.user$i@readintracker.test"
            phone        = "+1{0:D3}{1:D3}{2:D4}" -f (Get-Random -Min 200 -Max 999), (Get-Random -Min 200 -Max 999), (Get-Random -Min 1000 -Max 9999)
            countryCode  = $country
        } | ConvertTo-Json
        
        $person = Invoke-RestMethod -Method Post -Uri "$base/personnel" `
            -ContentType 'application/json' -Body $personBody -ErrorAction Stop
        
        $personnelIds += $person.id
        
        if ($i % 10 -eq 0) {
            Write-Host "✓ Created $i/$personnelCount personnel" -ForegroundColor Green
        }
    }
    catch {
        Write-Host "✗ Failed to create personnel $i : $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Host "✓ Created $($personnelIds.Count) personnel total" -ForegroundColor Green
Write-Host ""

write-Host "═" * 80 -ForegroundColor Cyan
Write-Host "Phase 3: Creating Random Read-Ins (Max $maxReadInsPerPerson per person)" -ForegroundColor Cyan
Write-Host "═" * 80 -ForegroundColor Cyan

foreach ($personId in $personnelIds) {
    # Random number of read-ins for this person (0 to $maxReadInsPerPerson)
    $readInsForPerson = Get-Random -Minimum 0 -Maximum ($maxReadInsPerPerson + 1)
    
    # Get random projects for this person (only if readInsForPerson > 0)
    if ($readInsForPerson -gt 0) {
        $selectedProjects = $projectIds | Get-Random -Count ([Math]::Min($readInsForPerson, $projectIds.Count))
    } else {
        $selectedProjects = @()
    }
    
    foreach ($projectId in $selectedProjects) {
        try {
            $readInBody = @{
                personnelId  = $personId
                projectId    = $projectId
                authorizedBy = "System"
                notes        = "Auto-generated test read-in"
            } | ConvertTo-Json
            
            $readIn = Invoke-RestMethod -Method Post -Uri "$base/readins" `
                -ContentType 'application/json' -Body $readInBody -ErrorAction Stop
            
            $readInCount++
            
            # Randomly decide to read out some
            if ((Get-Random -Minimum 0 -Maximum 100) -gt 70) {
                $readOutBody = @{
                    authorizedBy = "System"
                    notes        = "Auto-generated read-out"
                } | ConvertTo-Json
                
                Invoke-RestMethod -Method Patch -Uri "$base/readins/$($readIn.id)/readout" `
                    -ContentType 'application/json' -Body $readOutBody -ErrorAction Stop | Out-Null
            }
        }
        catch {
            Write-Host "✗ Failed to create read-in for person $personId, project $projectId : $($_.Exception.Message)" -ForegroundColor Red
        }
    }
}

Write-Host "✓ Created $readInCount read-ins total" -ForegroundColor Green
Write-Host ""

# Verify data
Write-Host "═" * 80 -ForegroundColor Cyan
Write-Host "Verification: Fetching created data" -ForegroundColor Cyan
Write-Host "═" * 80 -ForegroundColor Cyan

try {
    $allProjects = Invoke-RestMethod -Method Get -Uri "$base/projects" `
        -ContentType 'application/json' -ErrorAction Stop
    $allPersonnel = Invoke-RestMethod -Method Get -Uri "$base/personnel" `
        -ContentType 'application/json' -ErrorAction Stop
    
    Write-Host "✓ Total Projects in database: $($allProjects.Count)" -ForegroundColor Green
    Write-Host "✓ Total Personnel in database: $($allPersonnel.Count)" -ForegroundColor Green
    Write-Host "✓ Total Read-Ins created: $readInCount" -ForegroundColor Green
}
catch {
    Write-Host "✗ Failed to fetch verification data: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""
Write-Host "═" * 80 -ForegroundColor Cyan
Write-Host "Test Data Generation Complete!" -ForegroundColor Cyan
Write-Host "═" * 80 -ForegroundColor Cyan
Write-Host ""
Write-Host "Summary:" -ForegroundColor Yellow
Write-Host "  Projects:  $($projectIds.Count) created" -ForegroundColor Green
Write-Host "  Personnel: $($personnelIds.Count) created" -ForegroundColor Green
Write-Host "  Read-Ins:  $readInCount created" -ForegroundColor Green
Write-Host ""
