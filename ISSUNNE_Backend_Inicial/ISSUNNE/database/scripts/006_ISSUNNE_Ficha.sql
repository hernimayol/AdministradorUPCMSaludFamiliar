/* ISSUNNE - ficha del paciente
   Version: 0.6 - requiere haber ejecutado 005_ISSUNNE_Importacion.sql.
   - AtencionesUPCM: turnos cancelados, que se listan aparte y no cuentan como atención.
   - Pacientes: el sexo se guarda siempre igual (Femenino, Masculino o X). Lo importado quedaba como F o M.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
/* Las visitas ya importadas se clasifican una sola vez, al crear la columna: en la planilla, un turno cancelado
   tiene 0 en el N° de control. Si no tiene número, alcanza con que haya un motivo y ninguna medición ese día. */
IF COL_LENGTH('dbo.AtencionesUPCM','TurnoCancelado') IS NULL
BEGIN
    ALTER TABLE dbo.AtencionesUPCM ADD TurnoCancelado BIT NOT NULL CONSTRAINT DF_AtencionesUPCM_TurnoCancelado DEFAULT (0);
    EXEC(N'
        UPDATE a SET TurnoCancelado=1
        FROM dbo.AtencionesUPCM a
        WHERE (a.NumeroAtencion=0 OR (a.NumeroAtencion IS NULL AND a.MotivoAusenciaCancelacion IS NOT NULL))
          AND NOT EXISTS (SELECT 1 FROM dbo.SeguimientosUPCM s
                          WHERE s.RegistroUPCMId=a.RegistroUPCMId AND s.FechaControl=a.FechaAtencion);');
END
GO
UPDATE dbo.Pacientes SET Sexo=CASE Sexo WHEN N'F' THEN N'Femenino' WHEN N'M' THEN N'Masculino' ELSE N'X' END
WHERE Sexo IN (N'F',N'M',N'Otro');
GO

PRINT 'Ficha del paciente de ISSUNNE preparada correctamente.';
GO
