# Script para servir o projeto na rede local
# Execute: .\servir-rede.ps1

Write-Host "=== Configurar Servidor para Rede Local ===" -ForegroundColor Cyan
Write-Host ""

# Obter IP local
Write-Host "Obtendo IP local..." -ForegroundColor Yellow
$ipAddress = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object {$_.InterfaceAlias -notlike "*Loopback*" -and $_.IPAddress -notlike "169.254.*"} | Select-Object -First 1).IPAddress

if ($null -eq $ipAddress) {
    Write-Host "ERRO: Não foi possível obter o IP local!" -ForegroundColor Red
    Write-Host "Tente executar: ipconfig" -ForegroundColor Yellow
    exit 1
}

Write-Host "✓ IP Local encontrado: $ipAddress" -ForegroundColor Green
Write-Host ""

# Verificar se a porta está configurada no firewall
Write-Host "Verificando regras do firewall..." -ForegroundColor Yellow
$firewallRule = Get-NetFirewallRule -DisplayName "ASP.NET Core App" -ErrorAction SilentlyContinue

if ($null -eq $firewallRule) {
    Write-Host "Criando regra do firewall..." -ForegroundColor Yellow
    try {
        New-NetFirewallRule -DisplayName "ASP.NET Core App" -Direction Inbound -LocalPort 5017 -Protocol TCP -Action Allow -ErrorAction Stop | Out-Null
        Write-Host "✓ Regra do firewall criada" -ForegroundColor Green
    } catch {
        Write-Host "AVISO: Não foi possível criar regra do firewall automaticamente." -ForegroundColor Yellow
        Write-Host "Por favor, crie manualmente uma regra para a porta 5017" -ForegroundColor Yellow
    }
} else {
    Write-Host "✓ Regra do firewall já existe" -ForegroundColor Green
}

Write-Host ""
Write-Host "=== Informações de Acesso ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "O servidor estará disponível em:" -ForegroundColor Yellow
Write-Host "  Local:  http://localhost:5017" -ForegroundColor White
Write-Host "  Rede:   http://$ipAddress:5017" -ForegroundColor Green
Write-Host ""
Write-Host "Outras pessoas na mesma rede podem aceder usando:" -ForegroundColor Yellow
Write-Host "  http://$ipAddress:5017" -ForegroundColor Green
Write-Host ""
Write-Host "Pressione qualquer tecla para iniciar o servidor..." -ForegroundColor Cyan
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

Write-Host ""
Write-Host "Iniciando servidor..." -ForegroundColor Yellow
Write-Host ""

cd WebApplication1
dotnet run --urls "http://0.0.0.0:5017"

