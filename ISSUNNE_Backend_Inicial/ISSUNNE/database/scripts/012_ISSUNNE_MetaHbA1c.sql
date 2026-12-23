/* ISSUNNE - meta de HbA1c de UPCM
   Version: 0.12 - requiere haber ejecutado 011_ISSUNNE_SaludFamiliar.sql (las metas están en el 007).
   - MetasUPCM: agrega la HbA1c, menor a 7 %, en cada sede. Cada sede la puede cambiar después en la pantalla de metas.
   La HbA1c solo se acepta entre 3 y 25 %, así que una glucemia en mg/dL no se puede cargar como HbA1c.
   Se puede ejecutar más de una vez: no pisa la meta si ya se cambió.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
INSERT dbo.MetasUPCM(SedeId,Codigo,Valor)
SELECT s.SedeId, 'HBA1C', 7
FROM dbo.Sedes s
WHERE NOT EXISTS (SELECT 1 FROM dbo.MetasUPCM m WHERE m.SedeId=s.SedeId AND m.Codigo='HBA1C');
GO

PRINT 'Meta de HbA1c de ISSUNNE preparada correctamente.';
GO
