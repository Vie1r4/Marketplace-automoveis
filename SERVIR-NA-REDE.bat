@echo off
echo === Configurando Servidor para Rede Local ===
echo.

REM Obter IP local
for /f "tokens=2 delims=:" %%a in ('ipconfig ^| findstr /i "IPv4 Address"') do set "ipAddress=%%a"
set "ipAddress=%ipAddress:~1%"

REM Configurar firewall
echo Verificando regras do firewall...
netsh advfirewall firewall show rule name="ASP.NET Core App" >nul 2>&1
if %errorlevel% neq 0 (
    echo Criando regra do firewall...
    netsh advfirewall firewall add rule name="ASP.NET Core App" dir=in action=allow protocol=TCP localport=5017 >nul
    echo ^✓ Regra do firewall criada
) else (
    echo ^✓ Regra do firewall ja existe
)

echo.
echo ========================================
echo   Servidor disponivel em:
echo ========================================
echo   Local:  http://localhost:5017
if not "%ipAddress%"=="" (
    echo   Rede:   http://%ipAddress%:5017
    echo.
    echo Outras pessoas na mesma rede podem aceder usando:
    echo   http://%ipAddress%:5017
)
echo ========================================
echo.
echo Pressione qualquer tecla para iniciar o servidor...
pause >nul

cd WebApplication1
echo.
echo Hot Reload ativado - o servidor vai atualizar automaticamente quando fizeres alteracoes!
echo.
dotnet watch run --urls "http://0.0.0.0:5017"
pause
