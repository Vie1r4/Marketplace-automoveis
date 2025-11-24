@echo off
echo === Iniciando Servidor ===
echo.

REM Obter IP local
for /f "tokens=2 delims=:" %%a in ('ipconfig ^| findstr /i "IPv4 Address"') do set "ipAddress=%%a"
set "ipAddress=%ipAddress:~1%"

echo.
echo ========================================
echo   Servidor disponivel em:
echo ========================================
echo   Local:  http://localhost:5017
if not "%ipAddress%"=="" (
    echo   Rede:   http://%ipAddress%:5017
)
echo ========================================
echo.
echo Pressione qualquer tecla para iniciar o servidor...
pause >nul

cd WebApplication1
dotnet run --urls "http://0.0.0.0:5017"
pause
