-- Script para alterar colunas de User IDs de INT para NVARCHAR(450)
-- Execute este script no SQL Server Management Studio
-- Este script remove temporariamente as foreign keys, primary keys, altera os tipos, e depois recria tudo

USE MarketplaceVeiculos;
GO

-- ===================================================================
-- PASSO 1: Remover TODAS as Foreign Keys, Constraints, Índices e Primary Keys
-- ===================================================================

PRINT 'PASSO 1: Removendo TODAS as dependências...';
GO

-- Remover TODAS as Foreign Keys dinamicamente
DECLARE @sql NVARCHAR(MAX) = '';
SELECT @sql = @sql + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id)) 
    + '.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(fk.name) + ';' + CHAR(13)
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fk.object_id = fkc.constraint_object_id
WHERE (OBJECT_NAME(fkc.referenced_object_id) IN ('Comprador', 'Vendedor', 'Admin', 'AspNetUsers')
   OR COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) IN ('CompradorID', 'VendedorID', 'AdminID', 'Id'))
   OR (COL_NAME(fkc.parent_object_id, fkc.parent_column_id) IN ('CompradorID', 'VendedorID', 'AdminID', 'RemetenteID', 'DestinatarioID', 'AuthID')
       AND OBJECT_NAME(fkc.parent_object_id) IN ('Conversa', 'AvaliacaoVendedor', 'Favorito', 'Proposta', 'Anuncio', 'Mensagem', 'LogAcoes', 'Comprador', 'Vendedor', 'Admin'));

IF LEN(@sql) > 0
BEGIN
    PRINT 'Removendo Foreign Keys...';
    EXEC sp_executesql @sql;
    SET @sql = '';
END
GO

-- Remover TODAS as Constraints UNIQUE (incluindo índices únicos)
DECLARE @sql2 NVARCHAR(MAX) = '';
SELECT @sql2 = @sql2 + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) 
    + '.' + QUOTENAME(OBJECT_NAME(parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(name) + ';' + CHAR(13)
FROM sys.key_constraints
WHERE type IN ('UQ', 'PK')
  AND OBJECT_NAME(parent_object_id) IN ('Favorito', 'Comprador', 'Vendedor', 'Admin')
  AND (name LIKE 'UQ__%' OR name LIKE 'PK__%' OR name LIKE 'UQ_Favorito%');

IF LEN(@sql2) > 0
BEGIN
    PRINT 'Removendo Constraints UNIQUE e Primary Keys...';
    EXEC sp_executesql @sql2;
    SET @sql2 = '';
END
GO

-- Remover Primary Keys explicitamente (se ainda existirem)
IF EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Comprador') AND type = 'PK')
    ALTER TABLE [Comprador] DROP CONSTRAINT [PK__Comprado__E521A8AD9A41AE83];
GO

IF EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Vendedor') AND type = 'PK')
    ALTER TABLE [Vendedor] DROP CONSTRAINT [PK__Vendedor__2033EECCD295A2A8];
GO

IF EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Admin') AND type = 'PK')
    ALTER TABLE [Admin] DROP CONSTRAINT [PK__Admin__719FE4E89EC36FEE];
GO

-- Remover índice único da tabela Favorito (qualquer nome)
DECLARE @sql3 NVARCHAR(MAX) = '';
SELECT @sql3 = @sql3 + 'ALTER TABLE [Favorito] DROP CONSTRAINT ' + QUOTENAME(name) + ';' + CHAR(13)
FROM sys.key_constraints
WHERE parent_object_id = OBJECT_ID('Favorito')
  AND type = 'UQ';

IF LEN(@sql3) > 0
BEGIN
    PRINT 'Removendo índice único da tabela Favorito...';
    EXEC sp_executesql @sql3;
    SET @sql3 = '';
END
GO

-- ===================================================================
-- PASSO 2: Alterar tipos de dados das colunas
-- ===================================================================

PRINT 'PASSO 2: Alterando tipos de dados...';
GO

-- Primeiro: Alterar colunas que NÃO são Primary Keys
-- Conversa
ALTER TABLE [Conversa] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;
ALTER TABLE [Conversa] ALTER COLUMN [VendedorID] NVARCHAR(450) NULL;
GO

-- AvaliacaoVendedor
ALTER TABLE [AvaliacaoVendedor] ALTER COLUMN [VendedorID] NVARCHAR(450) NULL;
ALTER TABLE [AvaliacaoVendedor] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;
GO

-- Favorito
ALTER TABLE [Favorito] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;
GO

-- Proposta
ALTER TABLE [Proposta] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;
GO

-- Anuncio
ALTER TABLE [Anuncio] ALTER COLUMN [VendedorID] NVARCHAR(450) NULL;
GO

-- Mensagem
ALTER TABLE [Mensagem] ALTER COLUMN [RemetenteID] NVARCHAR(450) NULL;
ALTER TABLE [Mensagem] ALTER COLUMN [DestinatarioID] NVARCHAR(450) NULL;
GO

-- LogAcoes
ALTER TABLE [LogAcoes] ALTER COLUMN [AuthID] NVARCHAR(450) NULL;
GO

-- Depois: Alterar colunas que SÃO Primary Keys (Comprador, Vendedor, Admin)
-- Comprador
ALTER TABLE [Comprador] ALTER COLUMN [CompradorID] NVARCHAR(450) NOT NULL;
GO

-- Vendedor
ALTER TABLE [Vendedor] ALTER COLUMN [VendedorID] NVARCHAR(450) NOT NULL;
GO

-- Admin
ALTER TABLE [Admin] ALTER COLUMN [AdminID] NVARCHAR(450) NOT NULL;
GO

-- ===================================================================
-- PASSO 3: Recriar Primary Keys
-- ===================================================================

PRINT 'PASSO 3: Recriando Primary Keys...';
GO

-- Recriar Primary Key da tabela Comprador
IF NOT EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Comprador') AND type = 'PK')
    ALTER TABLE [Comprador] ADD CONSTRAINT [PK_Comprador_CompradorID] PRIMARY KEY ([CompradorID]);
GO

-- Recriar Primary Key da tabela Vendedor
IF NOT EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Vendedor') AND type = 'PK')
    ALTER TABLE [Vendedor] ADD CONSTRAINT [PK_Vendedor_VendedorID] PRIMARY KEY ([VendedorID]);
GO

-- Recriar Primary Key da tabela Admin
IF NOT EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Admin') AND type = 'PK')
    ALTER TABLE [Admin] ADD CONSTRAINT [PK_Admin_AdminID] PRIMARY KEY ([AdminID]);
GO

-- ===================================================================
-- PASSO 4: Recriar Foreign Keys
-- ===================================================================

PRINT 'PASSO 4: Recriando Foreign Keys...';
GO

-- Recriar Foreign Keys da tabela Conversa
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Comprador_CompradorID')
    ALTER TABLE [Conversa] ADD CONSTRAINT [FK_Conversa_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Vendedor_VendedorID')
    ALTER TABLE [Conversa] ADD CONSTRAINT [FK_Conversa_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela AvaliacaoVendedor
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Vendedor_VendedorID')
    ALTER TABLE [AvaliacaoVendedor] ADD CONSTRAINT [FK_AvaliacaoVendedor_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Comprador_CompradorID')
    ALTER TABLE [AvaliacaoVendedor] ADD CONSTRAINT [FK_AvaliacaoVendedor_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela Favorito
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Favorito_Comprador_CompradorID')
    ALTER TABLE [Favorito] ADD CONSTRAINT [FK_Favorito_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela Proposta
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Proposta_Comprador_CompradorID')
    ALTER TABLE [Proposta] ADD CONSTRAINT [FK_Proposta_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela Anuncio
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Anuncio_Vendedor_VendedorID')
    ALTER TABLE [Anuncio] ADD CONSTRAINT [FK_Anuncio_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela Mensagem
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Mensagem_AspNetUsers_RemetenteID')
    ALTER TABLE [Mensagem] ADD CONSTRAINT [FK_Mensagem_AspNetUsers_RemetenteID] 
        FOREIGN KEY ([RemetenteID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Mensagem_AspNetUsers_DestinatarioID')
    ALTER TABLE [Mensagem] ADD CONSTRAINT [FK_Mensagem_AspNetUsers_DestinatarioID] 
        FOREIGN KEY ([DestinatarioID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela LogAcoes
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_LogAcoes_AspNetUsers_AuthID')
    ALTER TABLE [LogAcoes] ADD CONSTRAINT [FK_LogAcoes_AspNetUsers_AuthID] 
        FOREIGN KEY ([AuthID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL;
GO

-- Recriar Foreign Keys das tabelas Comprador, Vendedor, Admin
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Comprador_AspNetUsers_CompradorID')
    ALTER TABLE [Comprador] ADD CONSTRAINT [FK_Comprador_AspNetUsers_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Vendedor_AspNetUsers_VendedorID')
    ALTER TABLE [Vendedor] ADD CONSTRAINT [FK_Vendedor_AspNetUsers_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Admin_AspNetUsers_AdminID')
    ALTER TABLE [Admin] ADD CONSTRAINT [FK_Admin_AspNetUsers_AdminID] 
        FOREIGN KEY ([AdminID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
GO

-- ===================================================================
-- PASSO 5: Recriar Constraint UNIQUE na tabela Favorito
-- ===================================================================

PRINT 'PASSO 5: Recriando Constraint UNIQUE...';
GO

-- Verificar se já existe e remover se necessário
IF EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Favorito') AND type = 'UQ')
BEGIN
    DECLARE @uqName NVARCHAR(128);
    SELECT @uqName = name FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Favorito') AND type = 'UQ';
    EXEC('ALTER TABLE [Favorito] DROP CONSTRAINT ' + QUOTENAME(@uqName));
END
GO

-- Recriar Constraint UNIQUE na tabela Favorito
IF NOT EXISTS (SELECT * FROM sys.key_constraints WHERE name = 'UQ_Favorito_Comprador_Anuncio' AND parent_object_id = OBJECT_ID('Favorito'))
BEGIN
    ALTER TABLE [Favorito] ADD CONSTRAINT [UQ_Favorito_Comprador_Anuncio] 
        UNIQUE ([CompradorID], [AnuncioID]);
    PRINT 'Constraint UNIQUE recriada na tabela Favorito.';
END
GO

PRINT '';
PRINT '========================================';
PRINT 'Script executado com sucesso!';
PRINT 'Todas as colunas de User IDs foram alteradas de INT para NVARCHAR(450).';
PRINT '========================================';
GO
