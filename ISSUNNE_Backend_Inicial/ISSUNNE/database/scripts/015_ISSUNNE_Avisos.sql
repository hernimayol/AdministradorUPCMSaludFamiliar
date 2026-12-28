/* ISSUNNE - avisos de turnos, HbA1c vencidas, importaciones con errores y cuentas bloqueadas
   Version: 0.15 - requiere haber ejecutado 014_ISSUNNE_HbA1cPorPaciente.sql.
   - Notificaciones: agrega Clave, para no repetir un aviso (por ejemplo, el de un mismo turno). Con la misma clave
     y el mismo tipo hay uno solo.
   - AtencionesSF: agrega ProximoTurno, la fecha en que el paciente de Salud Familiar tiene que volver. No está en la
     planilla: se carga en la ficha.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF COL_LENGTH('dbo.Notificaciones','Clave') IS NULL
    ALTER TABLE dbo.Notificaciones ADD Clave NVARCHAR(150) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_Notificaciones_Tipo_Clave' AND object_id=OBJECT_ID('dbo.Notificaciones'))
    CREATE UNIQUE INDEX UX_Notificaciones_Tipo_Clave ON dbo.Notificaciones(Tipo, Clave) WHERE Clave IS NOT NULL;
GO
IF COL_LENGTH('dbo.AtencionesSF','ProximoTurno') IS NULL
    ALTER TABLE dbo.AtencionesSF ADD ProximoTurno DATE NULL;
GO

PRINT 'Avisos de ISSUNNE preparados correctamente.';
GO
