# Guia de Deployment - Servir o Site Localmente

Este guia explica como fazer o seu computador servir como servidor e permitir que outras pessoas acedam ao site.

## 🌐 Opção 1: Acesso na Rede Local (Mesma Rede WiFi/Ethernet)

### Passo 1: Descobrir o Seu IP Local

**Windows:**
```powershell
ipconfig
```
Procure por "IPv4 Address" (exemplo: `192.168.1.100`)

**Linux/Mac:**
```bash
ifconfig
# ou
ip addr
```

### Passo 2: Configurar o ASP.NET Core para Aceitar Conexões Externas

Edite o ficheiro `WebApplication1/Properties/launchSettings.json`:

```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "http://0.0.0.0:5017",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    },
    "https": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "https://0.0.0.0:7221;http://0.0.0.0:5017",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

**OU** execute diretamente com:

```bash
cd WebApplication1
dotnet run --urls "http://0.0.0.0:5017"
```

### Passo 3: Configurar o Firewall do Windows

1. Abra o **Windows Defender Firewall**
2. Clique em **"Permitir uma aplicação através do firewall"**
3. Clique em **"Alterar definições"** → **"Permitir outra aplicação"**
4. Adicione o executável do .NET ou crie uma regra para a porta:

**Via PowerShell (como Administrador):**
```powershell
New-NetFirewallRule -DisplayName "ASP.NET Core App" -Direction Inbound -LocalPort 5017 -Protocol TCP -Action Allow
```

**Para HTTPS (porta 7221):**
```powershell
New-NetFirewallRule -DisplayName "ASP.NET Core HTTPS" -Direction Inbound -LocalPort 7221 -Protocol TCP -Action Allow
```

### Passo 4: Partilhar o Link

Outras pessoas na mesma rede podem aceder usando:

```
http://SEU_IP_LOCAL:5017
```

Exemplo: `http://192.168.1.100:5017`

---

## 🌍 Opção 2: Acesso da Internet (Fora da Rede Local)

Para permitir acesso de qualquer lugar na internet, tens várias opções:

### A) Usar ngrok (Mais Fácil - Recomendado para Testes)

1. **Instalar ngrok:**
   - Download: https://ngrok.com/download
   - Ou via Chocolatey: `choco install ngrok`

2. **Executar o projeto:**
   ```bash
   cd WebApplication1
   dotnet run
   ```

3. **Noutro terminal, criar túnel:**
   ```bash
   ngrok http 5017
   ```

4. **ngrok vai dar-te um link público:**
   ```
   Forwarding: https://abc123.ngrok.io -> http://localhost:5017
   ```

5. **Partilhar esse link** - Qualquer pessoa pode aceder!

**Nota:** A versão gratuita do ngrok tem limitações (link muda a cada reinício).

### B) Configurar Port Forwarding no Router

1. **Descobrir o IP do router:**
   - Geralmente `192.168.1.1` ou `192.168.0.1`
   - Ver no `ipconfig` como "Default Gateway"

2. **Aceder ao router:**
   - Abrir browser: `http://192.168.1.1`
   - Login (geralmente admin/admin ou admin/password)

3. **Configurar Port Forwarding:**
   - Procurar por "Port Forwarding" ou "Virtual Server"
   - Adicionar regra:
     - **Porta Externa:** 5017 (ou outra)
     - **Porta Interna:** 5017
     - **IP Interno:** Seu IP local (ex: 192.168.1.100)
     - **Protocolo:** TCP

4. **Descobrir IP Público:**
   - Aceder: https://whatismyipaddress.com/
   - Obtém o teu IP público (ex: `85.123.45.67`)

5. **Partilhar o link:**
   ```
   http://SEU_IP_PUBLICO:5017
   ```

**⚠️ AVISOS IMPORTANTES:**
- Isto expõe o teu computador à internet
- Usa apenas para desenvolvimento/testes
- Não recomendado para produção
- Pode ser bloqueado pelo ISP

### C) Usar Cloudflare Tunnel (Gratuito e Mais Seguro)

1. **Instalar cloudflared:**
   - Download: https://developers.cloudflare.com/cloudflare-one/connections/connect-apps/install-and-setup/

2. **Criar túnel:**
   ```bash
   cloudflared tunnel --url http://localhost:5017
   ```

3. **Vai dar-te um link público** similar ao ngrok

---

## 🔒 Considerações de Segurança

### Para Desenvolvimento/Testes:

✅ **OK usar:**
- Rede local (mesma WiFi)
- ngrok ou Cloudflare Tunnel
- Apenas para demonstrações curtas

❌ **NÃO usar em produção:**
- Port forwarding direto sem proteção
- Expor diretamente à internet sem firewall adequado
- Sem HTTPS em produção

### Recomendações:

1. **Use HTTPS em produção:**
   - Configurar certificado SSL
   - Usar porta 443

2. **Configure autenticação forte:**
   - Já está implementado com ASP.NET Identity

3. **Limite acesso:**
   - Use firewall para restringir IPs se necessário
   - Configure rate limiting

4. **Para produção real:**
   - Use serviços como Azure, AWS, ou DigitalOcean
   - Configure domínio próprio
   - Use certificado SSL válido

---

## 📝 Resumo Rápido

### Para acesso na mesma rede:
```bash
# 1. Descobrir IP
ipconfig  # Windows
ifconfig  # Linux/Mac

# 2. Executar com 0.0.0.0
cd WebApplication1
dotnet run --urls "http://0.0.0.0:5017"

# 3. Partilhar: http://SEU_IP:5017
```

### Para acesso da internet (ngrok):
```bash
# Terminal 1
cd WebApplication1
dotnet run

# Terminal 2
ngrok http 5017

# Partilhar o link do ngrok
```

---

## 🆘 Resolução de Problemas

### "Não consigo aceder de outro computador"

1. ✅ Verificar se o firewall permite a porta
2. ✅ Verificar se está a usar `0.0.0.0` e não `localhost`
3. ✅ Verificar se ambos os computadores estão na mesma rede
4. ✅ Tentar desativar temporariamente o firewall para testar

### "A conexão foi recusada"

1. ✅ Verificar se o servidor está a correr
2. ✅ Verificar se a porta está correta
3. ✅ Verificar regras do firewall

### "ngrok não funciona"

1. ✅ Verificar se o servidor local está a correr
2. ✅ Verificar se a porta está correta
3. ✅ Tentar reiniciar o ngrok

---

## 📚 Recursos Adicionais

- [Documentação ASP.NET Core Hosting](https://docs.microsoft.com/aspnet/core/fundamentals/servers/)
- [ngrok Documentation](https://ngrok.com/docs)
- [Cloudflare Tunnel](https://developers.cloudflare.com/cloudflare-one/connections/connect-apps/)

---

**Desenvolvido para o projeto Chassos**

