-- Script para alterar colunas de User IDs de INT para NVARCHAR(450)
-- Execute este script no SQL Server Management Studio

USE MarketplaceVeiculos;
GO

-- Desabilitar constraints temporariamente
ALTER TABLE [Conversa] NOCHECK CONSTRAINT ALL;
ALTER TABLE [AvaliacaoVendedor] NOCHECK CONSTRAINT ALL;
ALTER TABLE [Favorito] NOCHECK CONSTRAINT ALL;
ALTER TABLE [Proposta] NOCHECK CONSTRAINT ALL;
ALTER TABLE [Anuncio] NOCHECK CONSTRAINT ALL;
ALTER TABLE [Mensagem] NOCHECK CONSTRAINT ALL;
ALTER TABLE [LogAcoes] NOCHECK CONSTRAINT ALL;
ALTER TABLE [Comprador] NOCHECK CONSTRAINT ALL;
ALTER TABLE [Vendedor] NOCHECK CONSTRAINT ALL;
ALTER TABLE [Admin] NOCHECK CONSTRAINT ALL;
GO

-- Alterar tipos de dados
-- NOTA: Se houver dados, será necessário convertê-los primeiro
-- Como estamos a migrar para Identity, os dados antigos não são compatíveis
-- Recomendamos apagar os dados antigos ou fazer backup antes

-- Conversa
ALTER TABLE [Conversa] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;
ALTER TABLE [Conversa] ALTER COLUMN [VendedorID] NVARCHAR(450) NULL;

-- AvaliacaoVendedor
ALTER TABLE [AvaliacaoVendedor] ALTER COLUMN [VendedorID] NVARCHAR(450) NULL;
ALTER TABLE [AvaliacaoVendedor] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;

-- Favorito
ALTER TABLE [Favorito] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;

-- Proposta
ALTER TABLE [Proposta] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;

-- Anuncio
ALTER TABLE [Anuncio] ALTER COLUMN [VendedorID] NVARCHAR(450) NULL;

-- Mensagem
ALTER TABLE [Mensagem] ALTER COLUMN [RemetenteID] NVARCHAR(450) NULL;
ALTER TABLE [Mensagem] ALTER COLUMN [DestinatarioID] NVARCHAR(450) NULL;

-- LogAcoes
ALTER TABLE [LogAcoes] ALTER COLUMN [AuthID] NVARCHAR(450) NULL;

-- Comprador
ALTER TABLE [Comprador] ALTER COLUMN [CompradorID] NVARCHAR(450) NOT NULL;

-- Vendedor
ALTER TABLE [Vendedor] ALTER COLUMN [VendedorID] NVARCHAR(450) NOT NULL;

-- Admin
ALTER TABLE [Admin] ALTER COLUMN [AdminID] NVARCHAR(450) NOT NULL;
GO

-- Reabilitar constraints
ALTER TABLE [Conversa] CHECK CONSTRAINT ALL;
ALTER TABLE [AvaliacaoVendedor] CHECK CONSTRAINT ALL;
ALTER TABLE [Favorito] CHECK CONSTRAINT ALL;
ALTER TABLE [Proposta] CHECK CONSTRAINT ALL;
ALTER TABLE [Anuncio] CHECK CONSTRAINT ALL;
ALTER TABLE [Mensagem] CHECK CONSTRAINT ALL;
ALTER TABLE [LogAcoes] CHECK CONSTRAINT ALL;
ALTER TABLE [Comprador] CHECK CONSTRAINT ALL;
ALTER TABLE [Vendedor] CHECK CONSTRAINT ALL;
ALTER TABLE [Admin] CHECK CONSTRAINT ALL;
GO

