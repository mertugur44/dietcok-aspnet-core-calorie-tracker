SET NOCOUNT ON;
SELECT RunId, SourceCount, InsertedCount, RejectedCount, DuplicateCount,
       DATEDIFF_BIG(millisecond, StartedUtc, FinishedUtc) AS DatabaseMs
FROM etl.FoodRun ORDER BY RunId;

SELECT RunId, SourceRow, Reason
FROM etl.FoodReject ORDER BY RunId, TRY_CONVERT(int, SourceRow);

SELECT Id, Name, Calories, Protein, Carbs, Fat
FROM dbo.Foods
WHERE Name IN (N'Mercimek (100g)', N'Badem (100g)', N'Kivi (100g)',
               N'Pırasa (100g)', N'Nohut (100g)', N'Kefir (100ml)', N'Muz (100g)')
ORDER BY Id;

SELECT COUNT(*) AS FoodCount FROM dbo.Foods;
SELECT TRIM(Name) COLLATE Turkish_100_CI_AS AS FoodName, COUNT(*) AS Copies
FROM dbo.Foods
GROUP BY TRIM(Name) COLLATE Turkish_100_CI_AS
HAVING COUNT(*) > 1;
