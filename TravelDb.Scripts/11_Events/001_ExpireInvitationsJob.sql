-- Lokalt SQL Server Agent-job.
-- Azure SQL Database springer oprettelsen over.
-- Dynamisk SQL forhindrer Azure i at kompilere msdb-kaldene.

IF SERVERPROPERTY('EngineEdition') <> 5
BEGIN
    EXEC(N'
        DECLARE @ExpirationJobId UNIQUEIDENTIFIER;
        DECLARE @DailyScheduleId INT;
        DECLARE @TargetDatabase SYSNAME = DB_NAME();

        DECLARE @JobCommand NVARCHAR(MAX) = N''
            DECLARE @DeletedInvitationCount INT;

            EXEC dbo.ExpireInvitations
                @ExpiredCount = @DeletedInvitationCount OUTPUT;

            PRINT CONCAT(
                N''''Antal slettede invitationer: '''',
                @DeletedInvitationCount
            );
        '';

        SELECT @ExpirationJobId = job_id
        FROM msdb.dbo.sysjobs
        WHERE name = N''TravelDb - Expire invitations'';

        IF @ExpirationJobId IS NOT NULL
        BEGIN
            -- Opdater jobbet, hvis det allerede findes.
            EXEC msdb.dbo.sp_update_job
                @job_id = @ExpirationJobId,
                @enabled = 1,
                @description =
                    N''Sletter ubesvarede invitationer til rejser med startdato i dag eller tidligere i UTC.'';

            EXEC msdb.dbo.sp_update_jobstep
                @job_id = @ExpirationJobId,
                @step_id = 1,
                @step_name = N''Slet udløbne invitationer'',
                @subsystem = N''TSQL'',
                @database_name = @TargetDatabase,
                @command = @JobCommand;

            RETURN;
        END;

        -- Opret jobbet ved en ny opsætning.
        EXEC msdb.dbo.sp_add_job
            @job_name = N''TravelDb - Expire invitations'',
            @enabled = 1,
            @description =
                N''Sletter ubesvarede invitationer til rejser med startdato i dag eller tidligere i UTC.'',
            @job_id = @ExpirationJobId OUTPUT;

        EXEC msdb.dbo.sp_add_jobstep
            @job_id = @ExpirationJobId,
            @step_name = N''Slet udløbne invitationer'',
            @subsystem = N''TSQL'',
            @database_name = @TargetDatabase,
            @command = @JobCommand;

        -- Genbrug tidsplanen, hvis den allerede findes.
        SELECT @DailyScheduleId = schedule_id
        FROM msdb.dbo.sysschedules
        WHERE name = N''TravelDb - Invitations daily 02:00'';

        IF @DailyScheduleId IS NULL
        BEGIN
            EXEC msdb.dbo.sp_add_schedule
                @schedule_name =
                    N''TravelDb - Invitations daily 02:00'',
                @enabled = 1,
                @freq_type = 4,
                @freq_interval = 1,
                @active_start_time = 020000,
                @schedule_id = @DailyScheduleId OUTPUT;
        END;

        EXEC msdb.dbo.sp_attach_schedule
            @job_id = @ExpirationJobId,
            @schedule_id = @DailyScheduleId;

        EXEC msdb.dbo.sp_add_jobserver
            @job_id = @ExpirationJobId;
    ');
END;