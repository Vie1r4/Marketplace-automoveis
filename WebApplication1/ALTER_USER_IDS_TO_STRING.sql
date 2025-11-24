-- Script para alterar colunas de User IDs de INT para NVARCHAR(450)
-- Execute este script no SQL Server Management Studio
-- Este script remove temporariamente as foreign keys, altera os tipos, e depois recria as foreign keys

USE MarketplaceVeiculos;
GO

-- ===================================================================
-- PASSO 1: Remover TODAS as Foreign Keys e Índices que referenciam User IDs
-- ===================================================================

-- Remover Foreign Keys dinamicamente (encontra todas, independente do nome)
DECLARE @sql NVARCHAR(MAX) = '';

-- Remover Foreign Keys que referenciam CompradorID
SELECT @sql = @sql + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id)) 
    + '.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(fk.name) + ';' + CHAR(13)
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fk.object_id = fkc.constraint_object_id
WHERE OBJECT_NAME(fkc.referenced_object_id) = 'Comprador' 
  AND COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) = 'CompradorID';

IF LEN(@sql) > 0
BEGIN
    PRINT 'Removendo Foreign Keys que referenciam CompradorID...';
    EXEC sp_executesql @sql;
    SET @sql = '';
END
GO

-- Remover Foreign Keys que referenciam VendedorID
DECLARE @sql2 NVARCHAR(MAX) = '';
SELECT @sql2 = @sql2 + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id)) 
    + '.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(fk.name) + ';' + CHAR(13)
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fk.object_id = fkc.constraint_object_id
WHERE OBJECT_NAME(fkc.referenced_object_id) = 'Vendedor' 
  AND COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) = 'VendedorID';

IF LEN(@sql2) > 0
BEGIN
    PRINT 'Removendo Foreign Keys que referenciam VendedorID...';
    EXEC sp_executesql @sql2;
    SET @sql2 = '';
END
GO

-- Remover Foreign Keys que referenciam AdminID
DECLARE @sql3 NVARCHAR(MAX) = '';
SELECT @sql3 = @sql3 + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id)) 
    + '.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(fk.name) + ';' + CHAR(13)
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fk.object_id = fkc.constraint_object_id
WHERE OBJECT_NAME(fkc.referenced_object_id) = 'Admin' 
  AND COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) = 'AdminID';

IF LEN(@sql3) > 0
BEGIN
    PRINT 'Removendo Foreign Keys que referenciam AdminID...';
    EXEC sp_executesql @sql3;
    SET @sql3 = '';
END
GO

-- Remover Foreign Keys que referenciam AspNetUsers.Id (para Mensagem, LogAcoes, Comprador, Vendedor, Admin)
DECLARE @sql4 NVARCHAR(MAX) = '';
SELECT @sql4 = @sql4 + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id)) 
    + '.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(fk.name) + ';' + CHAR(13)
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fk.object_id = fkc.constraint_object_id
WHERE OBJECT_NAME(fkc.referenced_object_id) = 'AspNetUsers' 
  AND COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) = 'Id'
  AND (OBJECT_NAME(fkc.parent_object_id) IN ('Mensagem', 'LogAcoes', 'Comprador', 'Vendedor', 'Admin')
       OR COL_NAME(fkc.parent_object_id, fkc.parent_column_id) IN ('RemetenteID', 'DestinatarioID', 'AuthID', 'CompradorID', 'VendedorID', 'AdminID'));

IF LEN(@sql4) > 0
BEGIN
    PRINT 'Removendo Foreign Keys que referenciam AspNetUsers.Id...';
    EXEC sp_executesql @sql4;
    SET @sql4 = '';
END
GO

-- Remover Índices Únicos que dependem das colunas (ex: UQ__Favorito__347476DE36E5B68D)
DECLARE @sql5 NVARCHAR(MAX) = '';
SELECT @sql5 = @sql5 + 'DROP INDEX ' + QUOTENAME(i.name) + ' ON ' 
    + QUOTENAME(OBJECT_SCHEMA_NAME(i.object_id)) + '.' + QUOTENAME(OBJECT_NAME(i.object_id)) + ';' + CHAR(13)
FROM sys.indexes AS i
INNER JOIN sys.index_columns AS ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
WHERE i.is_unique = 1
  AND OBJECT_NAME(i.object_id) IN ('Favorito', 'Conversa', 'AvaliacaoVendedor', 'Proposta', 'Anuncio', 'Mensagem', 'LogAcoes', 'Comprador', 'Vendedor', 'Admin')
  AND COL_NAME(ic.object_id, ic.column_id) IN ('CompradorID', 'VendedorID', 'AdminID', 'RemetenteID', 'DestinatarioID', 'AuthID')
  AND i.name LIKE 'UQ__%';

IF LEN(@sql5) > 0
BEGIN
    PRINT 'Removendo Índices Únicos...';
    EXEC sp_executesql @sql5;
    SET @sql5 = '';
END
GO

-- ===================================================================
-- PASSO 2: Alterar tipos de dados das colunas
-- ===================================================================

PRINT 'Alterando tipos de dados...';
GO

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
-- PASSO 3: Recriar Foreign Keys (usando ON DELETE NO ACTION para evitar cascade paths)
-- ===================================================================

PRINT 'Recriando Foreign Keys...';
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

-- Recriar Índice Único na tabela Favorito (se necessário)
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'UQ_Favorito_Comprador_Anuncio' AND object_id = OBJECT_ID('Favorito'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UQ_Favorito_Comprador_Anuncio]
    ON [Favorito] ([CompradorID], [AnuncioID]);
    PRINT 'Índice único recriado na tabela Favorito.';
END
GO

PRINT 'Script executado com sucesso! Todas as colunas de User IDs foram alteradas de INT para NVARCHAR(450).';
GO
