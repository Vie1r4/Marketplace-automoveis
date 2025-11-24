#!/bin/bash
# Script de Setup para Linux/Mac
# Execute: chmod +x setup.sh && ./setup.sh

echo "=== Setup do Projeto Chassos ==="
echo ""

# Verificar .NET SDK
echo "Verificando .NET SDK..."
if ! command -v dotnet &> /dev/null; then
    echo "ERRO: .NET SDK não encontrado!"
    echo "Por favor, instale o .NET 8.0 SDK: https://dotnet.microsoft.com/download"
    exit 1
fi
DOTNET_VERSION=$(dotnet --version)
echo "✓ .NET SDK encontrado: $DOTNET_VERSION"

# Restaurar pacotes NuGet
echo ""
echo "Restaurando pacotes NuGet..."
cd WebApplication1
dotnet restore
if [ $? -ne 0 ]; then
    echo "ERRO: Falha ao restaurar pacotes!"
    exit 1
fi
echo "✓ Pacotes restaurados"

# Verificar se appsettings.json existe
echo ""
echo "Verificando configurações..."
if [ ! -f "appsettings.json" ]; then
    echo "AVISO: appsettings.json não encontrado!"
    echo "Copiando appsettings.example.json..."
    cp appsettings.example.json appsettings.json
    echo "✓ Ficheiro criado. Por favor, configure a connection string!"
else
    echo "✓ appsettings.json encontrado"
fi

# Verificar Entity Framework Tools
echo ""
echo "Verificando Entity Framework Tools..."
if ! dotnet tool list -g | grep -q "dotnet-ef"; then
    echo "Instalando Entity Framework Tools..."
    dotnet tool install --global dotnet-ef
    echo "✓ Entity Framework Tools instalado"
else
    echo "✓ Entity Framework Tools já instalado"
fi

# Instruções finais
echo ""
echo "=== Setup Concluído! ==="
echo ""
echo "Próximos passos:"
echo "1. Configure a connection string em WebApplication1/appsettings.json"
echo "2. Crie a base de dados 'MarketplaceVeiculos' no SQL Server"
echo "3. Execute as migrações:"
echo "   dotnet ef database update --context MarketplaceVeiculosContext"
echo "   dotnet ef database update --context ApplicationDbContext"
echo "4. Execute o projeto:"
echo "   dotnet run"
echo ""
echo "Para mais informações, consulte o README.md"

