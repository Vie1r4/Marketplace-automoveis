@echo off
echo === Setup do Projeto Chassos ===
echo.

REM Verificar .NET SDK
where dotnet >nul 2>&1
if %errorlevel% neq 0 (
    echo ERRO: .NET SDK nao encontrado!
    echo Por favor, instale o .NET 8.0 SDK: https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

echo Verificando .NET SDK...
for /f "tokens=*" %%i in ('dotnet --version') do set DOTNET_VERSION=%%i
echo .NET SDK encontrado: %DOTNET_VERSION%
echo.

echo Restaurando pacotes NuGet...
cd WebApplication1
dotnet restore
if %errorlevel% neq 0 (
    echo ERRO: Falha ao restaurar pacotes!
    pause
    exit /b 1
)
echo Pacotes restaurados
echo.

echo Verificando configuracoes...
if not exist "appsettings.json" (
    echo AVISO: appsettings.json nao encontrado!
    echo Copiando appsettings.example.json...
    copy "appsettings.example.json" "appsettings.json" >nul
    echo Ficheiro criado. Por favor, configure a connection string!
) else (
    echo appsettings.json encontrado
)
echo.

echo === Setup Concluido! ===
echo.
echo Proximos passos:
echo 1. Configure a connection string em WebApplication1\appsettings.json
echo 2. Crie a base de dados 'MarketplaceVeiculos' no SQL Server
echo 3. Execute as migracoes:
echo    dotnet ef database update --context MarketplaceVeiculosContext
echo    dotnet ef database update --context ApplicationDbContext
echo 4. Execute o projeto: INICIAR-SERVIDOR.bat
echo.
pause

