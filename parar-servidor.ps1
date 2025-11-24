# Script para parar o servidor
# Execute: .\parar-servidor.ps1

Write-Host "=== Parando Servidor ===" -ForegroundColor Yellow

$processes = Get-Process -Name "dotnet" -ErrorAction SilentlyContinue | Where-Object {
    $_.Path -like "*WebApplication1*" -or 
    $_.CommandLine -like "*WebApplication1*"
}

if ($processes) {
    $processes | Stop-Process -Force
    Write-Host "✓ Servidor parado" -ForegroundColor Green
} else {
    Write-Host "Nenhum servidor encontrado a correr" -ForegroundColor Yellow
}

