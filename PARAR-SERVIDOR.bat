@echo off
echo === Parando Servidor ===
taskkill /F /IM dotnet.exe /FI "WINDOWTITLE eq *WebApplication1*" 2>nul
if %errorlevel% equ 0 (
    echo Servidor parado com sucesso
) else (
    echo Nenhum servidor encontrado a correr
)
pause
