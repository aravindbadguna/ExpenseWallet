param(
    [string]$ResourceGroup = "rg-expensewallet",
    [string]$Location = "centralindia",
    [string]$SwaLocation = "eastus2",
    [string]$StaticWebAppName = "expensewallet-ui",
    [string]$BicepFile = "infra/main.bicep"
)

$ErrorActionPreference = "Stop"

Write-Host "1. Ensuring Microsoft.Web provider is registered..." -ForegroundColor Cyan
az provider register --namespace Microsoft.Web --wait | Out-Null

Write-Host "2. Creating resource group '$ResourceGroup' in '$Location'..." -ForegroundColor Cyan
az group create --name $ResourceGroup --location $Location | Out-Null

Write-Host "3. Deploying Bicep infrastructure ($BicepFile)..." -ForegroundColor Cyan
$apiUrl = az deployment group create `
    --resource-group $ResourceGroup `
    --template-file $BicepFile `
    --query "properties.outputs.apiUrl.value" `
    --output tsv

Write-Host "4. Creating Static Web App '$StaticWebAppName' in '$SwaLocation' (Free tier)..." -ForegroundColor Cyan
az staticwebapp create `
    --name $StaticWebAppName `
    --resource-group $ResourceGroup `
    --location $SwaLocation `
    --sku Free | Out-Null

$swaHostname = az staticwebapp show `
    --name $StaticWebAppName `
    --resource-group $ResourceGroup `
    --query "defaultHostname" `
    --output tsv

$swaToken = az staticwebapp secrets list `
    --name $StaticWebAppName `
    --resource-group $ResourceGroup `
    --query "properties.apiKey" `
    --output tsv

Write-Host "`n--- Deployment Outputs ---" -ForegroundColor Green
Write-Host "API Base URL (VITE_API_BASE_URL): $apiUrl/api/v1"
Write-Host "UI Origin (for Program.cs CORS) : https://$swaHostname"
Write-Host "SWA Token (GitHub Secret)       : $swaToken"

# Optional: update GitHub secret automatically if GitHub CLI (gh) is installed
if (Get-Command gh -ErrorAction SilentlyContinue) {
    Write-Host "`nUpdating GitHub secret AZURE_STATIC_WEB_APPS_API_TOKEN via gh CLI..." -ForegroundColor Cyan
    $swaToken | gh secret set AZURE_STATIC_WEB_APPS_API_TOKEN
    Write-Host "GitHub secret updated." -ForegroundColor Green
} else {
    Write-Host "`nTip: Copy the SWA Token above into:" -ForegroundColor Yellow
    Write-Host "GitHub -> Settings -> Secrets and variables -> Actions -> AZURE_STATIC_WEB_APPS_API_TOKEN"
}

Write-Host "`nNext steps:" -ForegroundColor Cyan
Write-Host "  1. Update VITE_API_BASE_URL in .env.production and .github/workflows/deploy-ui.yml"
Write-Host "  2. Update CORS WithOrigins(...) in Program.cs to include https://$swaHostname (no trailing slash)"
Write-Host "  3. Commit & push to main (or manually run deploy.yml and deploy-ui.yml)"