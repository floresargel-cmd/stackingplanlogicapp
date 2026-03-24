namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script constants used for synchronizing production data between source and target tables
    /// in the EPICS production workflow. These scripts are intended for use in data integration and ETL processes
    /// within the StackPlan application.
    /// </summary>
    public static class EpicsProductionSyncSqlScripts
    {
        /// <summary>
        /// SQL script to select all incomplete rows from the source EPICS production test table,
        /// ordered by press number and production order.
        /// </summary>
        public const string SelectIncompleteSourceRows = @"
SELECT *
FROM [dbo].[epicsProduction_Test]
WHERE completed = 0
ORDER BY pressnum, productionOrder;";

        /// <summary>
        /// SQL script to create a temporary table (#SourceEpicsProduction) for staging EPICS production data
        /// during synchronization. The table schema matches the relevant columns from the source.
        /// </summary>
        public const string CreateTempEpicsProductionTable = @"
CREATE TABLE #SourceEpicsProduction
(
    pressNum INT NULL,
    die NVARCHAR(50) NULL,
    productionOrder INT NULL,
    status INT NULL,
    totalQuantity INT NULL,
    quantityInBaskets INT NULL,
    temper NVARCHAR(50) NULL,
    length FLOAT NULL,
    linearDencity FLOAT NULL,
    profileSpacing FLOAT NULL,
    doubleLength BIT NULL,
    inComb BIT NULL,
    onNextBasket BIT NULL,
    onNextLayer BIT NULL,
    scheduleDate DATETIME NULL,
    scheduleShift NVARCHAR(50) NULL,
    soNum NVARCHAR(100) NULL,
    isVirtual BIT NULL,
    billetsNo INT NULL,
    billetLength FLOAT NULL,
    billetButtLength FLOAT NULL,
    scrapFrontLength FLOAT NULL,
    scrapRearLength FLOAT NULL,
    runOutLength FLOAT NULL,
    dieMultiplicity INT NULL,
    baskets INT NULL
);";

        /// <summary>
        /// SQL script to update existing rows in the target EPICS production table ([epicsProduction2])
        /// with data from the temporary source table. Updates fields and recalculates status based on quantities.
        /// </summary>
        public const string UpdateExistingTargetRows = @"
UPDATE target
SET
    target.pressNum = src.pressNum,
    target.productionOrder = src.productionOrder,
    target.totalQuantity = ISNULL(src.totalQuantity, 1),
    target.quantityInBaskets = ISNULL(src.quantityInBaskets, 0),
    target.temper = src.temper,
    target.length = src.length,
    target.linearDencity = src.linearDencity,
    target.profileSpacing = src.profileSpacing,
    target.doubleLength = src.doubleLength,
    target.inComb = src.inComb,
    target.onNextBasket = src.onNextBasket,
    target.onNextLayer = src.onNextLayer,
    target.scheduleDate = CAST(src.scheduleDate AS date),
    target.scheduleShift = src.scheduleShift,
    target.isVirtual = src.isVirtual,
    target.billetsNo = src.billetsNo,
    target.billetLength = src.billetLength,
    target.billetButtLength = src.billetButtLength,
    target.scrapFrontLength = src.scrapFrontLength,
    target.scrapRearLength = src.scrapRearLength,
    target.runOutLength = src.runOutLength,
    target.dieMultiplicity = src.dieMultiplicity,
    target.baskets = src.baskets,
    target.status = CASE
                        WHEN ISNULL(src.quantityInBaskets, 0) >= ISNULL(src.totalQuantity, 1) THEN 2
                        ELSE src.status
                    END
FROM [StackPlan].[dbo].[epicsProduction2] target
INNER JOIN #SourceEpicsProduction src
    ON target.die = src.die
   AND target.soNum = src.soNum;";

        /// <summary>
        /// SQL script to insert new rows into the target EPICS production table ([epicsProduction2])
        /// for any records present in the source but missing in the target. Sets status based on quantities.
        /// </summary>
        public const string InsertMissingTargetRows = @"
INSERT INTO [StackPlan].[dbo].[epicsProduction2]
(
    pressNum,
    die,
    productionOrder,
    status,
    totalQuantity,
    quantityInBaskets,
    temper,
    length,
    linearDencity,
    profileSpacing,
    doubleLength,
    inComb,
    onNextBasket,
    onNextLayer,
    scheduleDate,
    scheduleShift,
    soNum,
    isVirtual,
    billetsNo,
    billetLength,
    billetButtLength,
    scrapFrontLength,
    scrapRearLength,
    runOutLength,
    dieMultiplicity,
    baskets
)
SELECT
    src.pressNum,
    src.die,
    src.productionOrder,
    CASE
        WHEN ISNULL(src.quantityInBaskets, 0) >= ISNULL(src.totalQuantity, 1) THEN 2
        ELSE src.status
    END,
    ISNULL(src.totalQuantity, 1),
    ISNULL(src.quantityInBaskets, 0),
    src.temper,
    src.length,
    src.linearDencity,
    src.profileSpacing,
    src.doubleLength,
    src.inComb,
    src.onNextBasket,
    src.onNextLayer,
    CAST(src.scheduleDate AS date),
    src.scheduleShift,
    src.soNum,
    src.isVirtual,
    src.billetsNo,
    src.billetLength,
    src.billetButtLength,
    src.scrapFrontLength,
    src.scrapRearLength,
    src.runOutLength,
    src.dieMultiplicity,
    src.baskets
FROM #SourceEpicsProduction src
LEFT JOIN [StackPlan].[dbo].[epicsProduction2] target
    ON target.die = src.die
   AND target.soNum = src.soNum
WHERE target.soNum IS NULL;";

        /// <summary>
        /// SQL script to mark the 'admin' user as needing an update in the users table.
        /// Typically used to trigger downstream processes or notifications.
        /// </summary>
        public const string MarkAdminNeedsUpdate = @"
UPDATE [StackPlan].[dbo].[users]
SET needsupdate = 1
WHERE login = 'admin';";
    }
}
