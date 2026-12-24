-- Apply to an existing DietCok SQL Server database after selecting it in SSMS.
-- New databases get this index from the EF Core model.
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Consumptions')
      AND name = N'IX_Consumptions_UserId_Date_MealType'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Consumptions_UserId_Date_MealType
        ON dbo.Consumptions (UserId, [Date], MealType)
        INCLUDE (FoodId, Amount);
END;
