/* ISSUNNE - meta de HbA1c de cada paciente de UPCM
   Version: 0.14 - requiere haber ejecutado 013_ISSUNNE_Notificaciones.sql.
   - RegistroUPCM: agrega MetaHbA1c y MotivoMetaHbA1c. Si un paciente tiene meta propia (por la edad, otras enfermedades
     o riesgo de hipoglucemia), se usa en lugar de la de la sede. Vacía: vale la de la sede.
   La meta solo se acepta entre 3 y 25 %, igual que la de la sede.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF COL_LENGTH('dbo.RegistroUPCM','MetaHbA1c') IS NULL
    ALTER TABLE dbo.RegistroUPCM ADD MetaHbA1c DECIMAL(5,2) NULL;
GO
IF COL_LENGTH('dbo.RegistroUPCM','MotivoMetaHbA1c') IS NULL
    ALTER TABLE dbo.RegistroUPCM ADD MotivoMetaHbA1c NVARCHAR(300) NULL;
GO
IF OBJECT_ID('dbo.CK_RegistroUPCM_MetaHbA1c','C') IS NULL
    ALTER TABLE dbo.RegistroUPCM ADD CONSTRAINT CK_RegistroUPCM_MetaHbA1c
        CHECK (MetaHbA1c IS NULL OR (MetaHbA1c BETWEEN 3 AND 25 AND MotivoMetaHbA1c IS NOT NULL));
GO

PRINT 'Meta de HbA1c por paciente de ISSUNNE preparada correctamente.';
GO
