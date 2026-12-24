-- Run once in an empty DietCokPerf database after the app seeds Foods
-- and a benchmark account named perf_0001 has been registered.
USE DietCokPerf;
SET XACT_ABORT ON;
SET NOCOUNT ON;

IF (SELECT COUNT(*) FROM dbo.Users) <> 1
    OR NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'perf_0001' AND Id = 1)
    OR (SELECT COUNT(*) FROM dbo.Foods) <> 12
    OR EXISTS (SELECT 1 FROM dbo.Consumptions)
    THROW 50001, 'Expected a fresh benchmark database.', 1;

BEGIN TRANSACTION;
WITH Numbers AS (
    SELECT a.n + 16 * b.n AS n
    FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12),(13),(14),(15)) a(n)
    CROSS JOIN (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12),(13),(14),(15)) b(n)
)
INSERT dbo.Users (Username, Password, DailyCalorieGoal)
SELECT N'perf_' + RIGHT('0000' + CAST(n + 1 AS varchar(4)), 4), N'!', 2000
FROM Numbers WHERE n > 0 ORDER BY n;

WITH Digits AS (
    SELECT n FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) d(n)
), Days AS (
    SELECT a.n + 10 * b.n + 100 * c.n AS n
    FROM Digits a CROSS JOIN Digits b CROSS JOIN Digits c
), Foods AS (
    SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) - 1 AS n FROM dbo.Foods
)
INSERT dbo.Consumptions (UserId, FoodId, [Date], MealType, Amount)
SELECT u.Id, f.Id, DATEADD(day, d.n, CONVERT(date, '20240101')), m.n % 4,
       (1 + (u.Id + d.n + m.n) % 12) / 4.0
FROM Days d CROSS JOIN dbo.Users u
CROSS JOIN (VALUES (0),(1),(2),(3),(4),(5),(6),(7)) m(n)
JOIN Foods f ON f.n = (u.Id + d.n + m.n) % 12
WHERE d.n < 730
ORDER BY d.n, u.Id, m.n;
COMMIT;

UPDATE STATISTICS dbo.Consumptions WITH FULLSCAN;
UPDATE STATISTICS dbo.Foods WITH FULLSCAN;
SELECT COUNT_BIG(*) AS RowsLoaded, COUNT(DISTINCT UserId) AS Users,
       MIN([Date]) AS FirstDay, MAX([Date]) AS LastDay
FROM dbo.Consumptions;
