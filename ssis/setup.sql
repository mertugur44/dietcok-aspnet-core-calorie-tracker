-- Run against a database initialized by DietCok.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.Foods', N'U') IS NULL
    THROW 50000, 'Initialize the DietCok application database first.', 1;
GO
IF SCHEMA_ID(N'etl') IS NULL EXEC(N'CREATE SCHEMA etl');
GO
IF OBJECT_ID(N'etl.FoodStage', N'U') IS NULL
CREATE TABLE etl.FoodStage (
    StageId bigint IDENTITY PRIMARY KEY, SourceRow nvarchar(255), Name nvarchar(255), Calories nvarchar(255),
    Protein nvarchar(255), Carbs nvarchar(255), Fat nvarchar(255)
);
IF OBJECT_ID(N'etl.FoodRun', N'U') IS NULL
CREATE TABLE etl.FoodRun (
    RunId bigint IDENTITY PRIMARY KEY, StartedUtc datetime2(3) NOT NULL,
    FinishedUtc datetime2(3), SourceCount int, InsertedCount int,
    RejectedCount int, DuplicateCount int
);
IF OBJECT_ID(N'etl.FoodReject', N'U') IS NULL
CREATE TABLE etl.FoodReject (
    RunId bigint NOT NULL REFERENCES etl.FoodRun(RunId),
    SourceRow nvarchar(255), Name nvarchar(255), Calories nvarchar(255),
    Protein nvarchar(255), Carbs nvarchar(255), Fat nvarchar(255),
    Reason varchar(40) NOT NULL
);
GO
CREATE OR ALTER PROCEDURE etl.BeginFoodImport
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @status int;
    EXEC @status = sys.sp_getapplock @Resource=N'DietCok.FoodImport',
        @LockMode='Exclusive', @LockOwner='Session', @LockTimeout=0;
    IF @status < 0 THROW 50001, 'Another food import is running.', 1;
    TRUNCATE TABLE etl.FoodStage;
    INSERT etl.FoodRun (StartedUtc) VALUES (SYSUTCDATETIME());
END;
GO
CREATE OR ALTER PROCEDURE etl.FinishFoodImport
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF APPLOCK_MODE('public', 'DietCok.FoodImport', 'Session') <> 'Exclusive'
        THROW 50002, 'The package must retain the SQL connection.', 1;

    BEGIN TRANSACTION;
    DECLARE @run bigint = (SELECT MAX(RunId) FROM etl.FoodRun);
    WITH Clean AS (
        SELECT s.StageId, s.SourceRow, NULLIF(TRIM(s.Name), N'') AS FoodName,
            NULLIF(TRIM(s.Calories), N'') AS Kcal,
            NULLIF(REPLACE(TRIM(s.Protein), ',', '.'), N'') AS P,
            NULLIF(REPLACE(TRIM(s.Carbs), ',', '.'), N'') AS C,
            NULLIF(REPLACE(TRIM(s.Fat), ',', '.'), N'') AS F
        FROM etl.FoodStage s
    ), Typed AS (
        SELECT *, TRY_CONVERT(int, SourceRow) AS RowNo, TRY_CONVERT(int, Kcal) AS Calories,
            TRY_CONVERT(decimal(12,4), P) AS Protein,
            TRY_CONVERT(decimal(12,4), C) AS Carbs,
            TRY_CONVERT(decimal(12,4), F) AS Fat
        FROM Clean
    )
    SELECT *, CASE
        WHEN RowNo IS NULL OR RowNo <= 0 THEN 'INVALID_ROW_NUMBER'
        WHEN COUNT(*) OVER (PARTITION BY RowNo) > 1 THEN 'DUPLICATE_ROW_NUMBER'
        WHEN FoodName IS NULL THEN 'MISSING_NAME'
        WHEN Kcal IS NULL THEN 'MISSING_CALORIES'
        WHEN Calories IS NULL OR Calories < 0 THEN 'INVALID_CALORIES'
        WHEN P IS NOT NULL AND (Protein IS NULL OR Protein < 0) THEN 'INVALID_PROTEIN'
        WHEN C IS NOT NULL AND (Carbs IS NULL OR Carbs < 0) THEN 'INVALID_CARBS'
        WHEN F IS NOT NULL AND (Fat IS NULL OR Fat < 0) THEN 'INVALID_FAT'
        END AS Reason
    INTO #Rows FROM Typed;

    INSERT etl.FoodReject (RunId, SourceRow, Name, Calories, Protein, Carbs, Fat, Reason)
    SELECT @run, s.SourceRow, s.Name, s.Calories, s.Protein, s.Carbs, s.Fat, r.Reason
    FROM etl.FoodStage s JOIN #Rows r ON r.StageId = s.StageId
    WHERE r.Reason IS NOT NULL;

    DECLARE @rejected int = @@ROWCOUNT;
    DECLARE @total int = (SELECT COUNT(*) FROM #Rows);
    WITH Candidates AS (
        SELECT *, ROW_NUMBER() OVER (
            PARTITION BY FoodName COLLATE Turkish_100_CI_AS ORDER BY RowNo
        ) AS RankInFile
        FROM #Rows WHERE Reason IS NULL
    )
    INSERT dbo.Foods (Name, Calories, Protein, Carbs, Fat)
    SELECT FoodName, Calories, Protein, Carbs, Fat
    FROM Candidates c
    WHERE RankInFile = 1 AND NOT EXISTS (
        SELECT 1 FROM dbo.Foods f WITH (UPDLOCK, HOLDLOCK)
        WHERE TRIM(f.Name) COLLATE Turkish_100_CI_AS = c.FoodName COLLATE Turkish_100_CI_AS
    );
    DECLARE @inserted int = @@ROWCOUNT;
    UPDATE etl.FoodRun
    SET FinishedUtc = SYSUTCDATETIME(), SourceCount = @total, InsertedCount = @inserted,
        RejectedCount = @rejected, DuplicateCount = @total - @rejected - @inserted
    WHERE RunId = @run;
    COMMIT;
    EXEC sys.sp_releaseapplock @Resource=N'DietCok.FoodImport', @LockOwner='Session';
END;
GO
