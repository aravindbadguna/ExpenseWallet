param(
    [string]$ResourceGroup = "rg-expensewallet"
)

$ErrorActionPreference = "Stop"

Write-Host "Deleting resource group '$ResourceGroup'..." -ForegroundColor Yellow
az group delete --name $ResourceGroup --yes

Write-Host "Verifying deletion..." -ForegroundColor Cyan
$exists = az group exists --name $ResourceGroup

if ($exists -eq "false") {
    Write-Host "Resource group '$ResourceGroup' has been completely deleted." -ForegroundColor Green
} else {
    Write-Host "Resource group '$ResourceGroup' still exists (exists = $exists)." -ForegroundColor Red
}