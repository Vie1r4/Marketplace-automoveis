# Script de Setup para Windows
# Execute: .\setup.ps1

Write-Host "=== Setup do Projeto Chassos ===" -ForegroundColor Cyan
Write-Host ""

# Verificar .NET SDK
Write-Host "Verificando .NET SDK..." -ForegroundColor Yellow
$dotnetVersion = dotnet --version 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERRO: .NET SDK não encontrado!" -ForegroundColor Red
    Write-Host "Por favor, instale o .NET 8.0 SDK: https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    exit 1
}
Write-Host "✓ .NET SDK encontrado: $dotnetVersion" -ForegroundColor Green

# Restaurar pacotes NuGet
Write-Host ""
Write-Host "Restaurando pacotes NuGet..." -ForegroundColor Yellow
cd WebApplication1
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERRO: Falha ao restaurar pacotes!" -ForegroundColor Red
    exit 1
}
Write-Host "✓ Pacotes restaurados" -ForegroundColor Green

# Verificar se appsettings.json existe
Write-Host ""
Write-Host "Verificando configurações..." -ForegroundColor Yellow
if (-not (Test-Path "appsettings.json")) {
    Write-Host "AVISO: appsettings.json não encontrado!" -ForegroundColor Yellow
    Write-Host "Copiando appsettings.example.json..." -ForegroundColor Yellow
    Copy-Item "appsettings.example.json" "appsettings.json"
    Write-Host "✓ Ficheiro criado. Por favor, configure a connection string!" -ForegroundColor Green
} else {
    Write-Host "✓ appsettings.json encontrado" -ForegroundColor Green
}

# Verificar Entity Framework Tools
Write-Host ""
Write-Host "Verificando Entity Framework Tools..." -ForegroundColor Yellow
$efInstalled = dotnet tool list -g | Select-String "dotnet-ef"
if (-not $efInstalled) {
    Write-Host "Instalando Entity Framework Tools..." -ForegroundColor Yellow
    dotnet tool install --global dotnet-ef
    Write-Host "✓ Entity Framework Tools instalado" -ForegroundColor Green
} else {
    Write-Host "✓ Entity Framework Tools já instalado" -ForegroundColor Green
}

# Instruções finais
Write-Host ""
Write-Host "=== Setup Concluído! ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "Próximos passos:" -ForegroundColor Yellow
Write-Host "1. Configure a connection string em WebApplication1/appsettings.json" -ForegroundColor White
Write-Host "2. Crie a base de dados 'MarketplaceVeiculos' no SQL Server" -ForegroundColor White
Write-Host "3. Execute as migrações:" -ForegroundColor White
Write-Host "   dotnet ef database update --context MarketplaceVeiculosContext" -ForegroundColor Gray
Write-Host "   dotnet ef database update --context ApplicationDbContext" -ForegroundColor Gray
Write-Host "4. Execute o projeto:" -ForegroundColor White
Write-Host "   dotnet run" -ForegroundColor Gray
Write-Host ""
Write-Host "Para mais informações, consulte o README.md" -ForegroundColor Cyan

