BEGIN TRANSACTION;
GO

ALTER TABLE [Reclamos] ADD [Estado] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Reclamos] ADD [MontoRefacturado] decimal(18,2) NOT NULL DEFAULT 0.0;
GO

ALTER TABLE [Reclamos] ADD [Resolutor] nvarchar(100) NULL;
GO

ALTER TABLE [Reclamos] ADD [ResultadoFinal] int NULL;
GO

ALTER TABLE [Reclamos] ADD [TipoReclamo] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [OrdenesTrabajo] ADD [ActaGenerada] bit NOT NULL DEFAULT CAST(0 AS bit);
GO

ALTER TABLE [OrdenesTrabajo] ADD [FechaVisita] datetime2 NULL;
GO

ALTER TABLE [OrdenesTrabajo] ADD [LecturaTomada] decimal(18,2) NULL;
GO

ALTER TABLE [HistoricosConsumo] ADD [CambioMedidor] bit NOT NULL DEFAULT CAST(0 AS bit);
GO

ALTER TABLE [HistoricosConsumo] ADD [Lectura] decimal(18,2) NOT NULL DEFAULT 0.0;
GO

ALTER TABLE [HistoricosConsumo] ADD [MedidorTipo] nvarchar(30) NOT NULL DEFAULT N'';
GO

ALTER TABLE [HistoricosConsumo] ADD [TipoLectura] nvarchar(30) NOT NULL DEFAULT N'';
GO

ALTER TABLE [EvaluacionesReclamo] ADD [ErrorDetectado] bit NOT NULL DEFAULT CAST(0 AS bit);
GO

ALTER TABLE [EvaluacionesReclamo] ADD [PromedioCalculado] decimal(18,2) NOT NULL DEFAULT 0.0;
GO

ALTER TABLE [EvaluacionesReclamo] ADD [ReglaVersion] nvarchar(30) NOT NULL DEFAULT N'';
GO

ALTER TABLE [EvaluacionesReclamo] ADD [RequiereContraste] bit NOT NULL DEFAULT CAST(0 AS bit);
GO

ALTER TABLE [EvaluacionesReclamo] ADD [SuperaCuarentaPorciento] bit NOT NULL DEFAULT CAST(0 AS bit);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260303210201_ExpandirModeloProcesoReclamos', N'8.0.24');
GO

COMMIT;
GO

