@echo off
echo === Configurando Servidor para Rede Local ===
echo.

REM Configurar firewall
netsh advfirewall firewall add rule name="ASP.NET Core App" dir=in action=allow protocol=TCP localport=5017 >nul 2>&1

echo Servidor disponivel em:
echo   Local:  http://localhost:5017
echo   Rede:   http://[SEU_IP]:5017
echo.
echo Pressione qualquer tecla para iniciar o servidor...
pause >nul

cd WebApplication1
dotnet run --urls "http://0.0.0.0:5017"
