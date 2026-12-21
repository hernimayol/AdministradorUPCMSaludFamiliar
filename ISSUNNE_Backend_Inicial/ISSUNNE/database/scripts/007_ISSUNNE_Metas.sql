/* ISSUNNE - metas de UPCM
   Version: 0.7 - requiere haber ejecutado 006_ISSUNNE_Ficha.sql.
   - MetasUPCM: el valor de cada meta en cada sede. Las dos arrancan con los de la planilla.
   Qué mide cada una y si es un máximo o un mínimo está en backend/ISSUNNE.Api/Planillas/Metas.cs.
   Falta HbA1c: se agrega cuando el equipo médico confirme si esa columna tiene glucemias.
   Se puede ejecutar más de una vez: no pisa las metas que ya se cambiaron.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF OBJECT_ID('dbo.MetasUPCM','U') IS NULL
CREATE TABLE dbo.MetasUPCM (
    SedeId SMALLINT NOT NULL CONSTRAINT FK_MetasUPCM_Sede FOREIGN KEY REFERENCES dbo.Sedes(SedeId),
    Codigo VARCHAR(20) NOT NULL,
    Valor DECIMAL(7,2) NOT NULL,
    CONSTRAINT PK_MetasUPCM PRIMARY KEY(SedeId,Codigo)
);
GO
INSERT dbo.MetasUPCM(SedeId,Codigo,Valor)
SELECT s.SedeId, v.Codigo, v.Valor
FROM dbo.Sedes s CROSS JOIN (VALUES ('PAS',130),('PAD',80),('LDL',70),('TG',150),('ACTIVIDAD',150),('ADHERENCIA',80)) v(Codigo,Valor)
WHERE NOT EXISTS (SELECT 1 FROM dbo.MetasUPCM m WHERE m.SedeId=s.SedeId AND m.Codigo=v.Codigo);
GO

PRINT 'Metas de ISSUNNE preparadas correctamente.';
GO
