/* ISSUNNE - importación de planillas
   Version: 0.5 - requiere haber ejecutado 004_ISSUNNE_Sedes.sql.
   - Importaciones: la sede a la que pertenecen los datos del archivo.
   - FilasImportacion: la hoja de cada fila (un archivo puede traer varias) y lo que se corrigió al revisarla.
   - RegistroSaludFamiliar: grupo familiar, que está en la planilla y no tenía columna.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF COL_LENGTH('dbo.RegistroSaludFamiliar','GrupoFamiliar') IS NULL
    ALTER TABLE dbo.RegistroSaludFamiliar ADD GrupoFamiliar NVARCHAR(300) NULL;
GO

/* Las dos tablas estaban sin uso: si tuvieran filas, quedan en Corrientes. */
IF COL_LENGTH('dbo.Importaciones','SedeId') IS NULL
    ALTER TABLE dbo.Importaciones ADD SedeId SMALLINT NULL
        CONSTRAINT FK_Importaciones_Sede FOREIGN KEY REFERENCES dbo.Sedes(SedeId);
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.Importaciones') AND name='SedeId' AND is_nullable=1)
BEGIN
    UPDATE dbo.Importaciones SET SedeId=(SELECT SedeId FROM dbo.Sedes WHERE Codigo='CORRIENTES') WHERE SedeId IS NULL;
    ALTER TABLE dbo.Importaciones ALTER COLUMN SedeId SMALLINT NOT NULL;
END
GO
IF COL_LENGTH('dbo.FilasImportacion','Hoja') IS NULL
    ALTER TABLE dbo.FilasImportacion ADD Hoja NVARCHAR(120) NOT NULL CONSTRAINT DF_FilasImportacion_Hoja DEFAULT (N'');
IF COL_LENGTH('dbo.FilasImportacion','TipoHoja') IS NULL
    ALTER TABLE dbo.FilasImportacion ADD TipoHoja VARCHAR(20) NOT NULL CONSTRAINT DF_FilasImportacion_TipoHoja DEFAULT ('');
IF COL_LENGTH('dbo.FilasImportacion','Correcciones') IS NULL
    ALTER TABLE dbo.FilasImportacion ADD Correcciones NVARCHAR(MAX) NULL;
ALTER TABLE dbo.FilasImportacion ALTER COLUMN MensajeValidacion NVARCHAR(MAX) NULL;
GO
/* El número de fila se repite entre las hojas del mismo archivo. */
IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name='UQ_FilasImportacion_Origen')
    ALTER TABLE dbo.FilasImportacion DROP CONSTRAINT UQ_FilasImportacion_Origen;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_FilasImportacion_Hoja_Fila' AND object_id=OBJECT_ID('dbo.FilasImportacion'))
    CREATE UNIQUE INDEX UX_FilasImportacion_Hoja_Fila ON dbo.FilasImportacion(ImportacionId,Hoja,NumeroFilaOrigen);
GO

PRINT 'Importación de planillas de ISSUNNE preparada correctamente.';
GO
