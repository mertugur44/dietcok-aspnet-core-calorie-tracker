-- RPC statements captured from the application with the benchmark parameters.
-- Run each batch on the matching schema. Repeat the batch with GO 5 to warm the plan. Take a Query Store
-- snapshot before and after GO 40, then subtract per-plan totals.
USE DietCokPerf;
SET NOCOUNT ON;
GO
-- Baseline
exec sp_executesql N'SELECT [c].[Id], [c].[Amount], [c].[Date], [c].[FoodId], [c].[MealType], [c].[UserId], [f].[Id], [f].[Calories], [f].[Carbs], [f].[Fat], [f].[Name], [f].[Protein]
FROM [Consumptions] AS [c]
INNER JOIN [Foods] AS [f] ON [c].[FoodId] = [f].[Id]
WHERE [c].[UserId] = @__user_Id_0 AND [c].[Date] = @__localDate_1
ORDER BY [c].[MealType]',N'@__user_Id_0 bigint,@__localDate_1 date',@__user_Id_0=1,@__localDate_1='2025-03-15';
GO
exec sp_executesql N'SELECT [c].[Id], [c].[Amount], [c].[Date], [c].[FoodId], [c].[MealType], [c].[UserId], [f].[Id], [f].[Calories], [f].[Carbs], [f].[Fat], [f].[Name], [f].[Protein]
FROM [Consumptions] AS [c]
INNER JOIN [Foods] AS [f] ON [c].[FoodId] = [f].[Id]
WHERE [c].[UserId] = @__user_Id_0 AND [c].[Date] >= @__startDate_1 AND [c].[Date] <= @__endDate_2',N'@__user_Id_0 bigint,@__startDate_1 date,@__endDate_2 date',@__user_Id_0=1,@__startDate_1='2025-03-01',@__endDate_2='2025-03-31';
GO
-- Optimized
exec sp_executesql N'SELECT [c].[Id], [c].[Amount], [c].[Date], [c].[FoodId], [c].[MealType], [c].[UserId], [f].[Id], [f].[Calories], [f].[Carbs], [f].[Fat], [f].[Name], [f].[Protein]
FROM [Consumptions] AS [c]
INNER JOIN [Foods] AS [f] ON [c].[FoodId] = [f].[Id]
WHERE [c].[UserId] = @__user_Id_0 AND [c].[Date] = @__localDate_1
ORDER BY [c].[MealType]',N'@__user_Id_0 bigint,@__localDate_1 date',@__user_Id_0=1,@__localDate_1='2025-03-15';
GO
exec sp_executesql N'SELECT [c].[Date], [c].[Amount], [f].[Calories], [f].[Protein], [f].[Carbs], [f].[Fat]
FROM [Consumptions] AS [c]
INNER JOIN [Foods] AS [f] ON [c].[FoodId] = [f].[Id]
WHERE [c].[UserId] = @__user_Id_0 AND [c].[Date] >= @__startDate_1 AND [c].[Date] <= @__endDate_2',N'@__user_Id_0 bigint,@__startDate_1 date,@__endDate_2 date',@__user_Id_0=1,@__startDate_1='2025-03-01',@__endDate_2='2025-03-31';
GO
