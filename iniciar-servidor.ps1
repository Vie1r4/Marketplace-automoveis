# Script para iniciar o servidor na rede local
# Execute: .\iniciar-servidor.ps1

Write-Host "=== Iniciando Servidor ===" -ForegroundColor Cyan
Write-Host ""

# Obter IP local
$ipAddress = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object {$_.InterfaceAlias -notlike "*Loopback*" -and $_.IPAddress -notlike "169.254.*"} | Select-Object -First 1).IPAddress

if ($null -eq $ipAddress) {
    $ipAddress = "SEU_IP"
}

Write-Host "Servidor disponível em:" -ForegroundColor Yellow
Write-Host "  Local:  http://localhost:5017" -ForegroundColor White
Write-Host "  Rede:   http://$ipAddress:5017" -ForegroundColor Green
Write-Host ""
Write-Host "Pressione Ctrl+C para parar o servidor" -ForegroundColor Cyan
Write-Host ""

cd WebApplication1
dotnet run --urls "http://0.0.0.0:5017"

