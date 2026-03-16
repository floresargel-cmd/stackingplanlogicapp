namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Holds T-SQL script constants used to synchronize EPICS production rows from the source
    /// table ([dbo].[epicsProduction_Test]) into the target StackPlan table ([StackPlan].[dbo].[epicsProduction2]).
    /// </summary>
    /// <remarks>
    /// Intended usage pattern (example):
    /// 1. Execute <see cref="CreateTempEpicsProductionTable"/> to create a session-scoped temp table (#SourceEpicsProduction).
    /// 2. Populate #SourceEpicsProduction with rows selected by <see cref="SelectIncompleteSourceRows"/> (or by custom SELECT).
    /// 3. Run <see cref="UpdateExistingTargetRows"/> to update existing target rows based on the temp table.
    /// 4. Run <see cref="InsertMissingTargetRows"/> to insert rows that do not exist in the target.
    /// 5. Optionally run <see cref="MarkAdminNeedsUpdate"/> to flag the admin user for an update.
    ///
    /// Notes:
    /// - These scripts assume execution against the SQL Server instance that hosts the StackPlan database
    ///   and that the session's connection context is able to reference the listed databases/tables.
    /// - The scripts use a temporary table named #SourceEpicsProduction; ensure population of that table
    ///   before calling the update/insert scripts in the same connection/session.
    /// - The scripts apply defaulting via ISNULL for certain numeric fields (e.g., totalQuantity defaults to 1)
    ///   and cast scheduleDate to date (dropping time portion).
    /// - Consider wrapping the sequence in an explicit transaction for atomicity.
    /// </remarks>
    public static class EpicsProductionSyncSqlScripts
    {
        /// <summary>
        /// Selects rows from the source EPICS table that are not yet marked as completed.
        /// </summary>
        /// <remarks>
        /// - Source table: [dbo].[epicsProduction_Test]
        /// - Filters: completed = 0
        /// - Ordering: pressnum, productionOrder
        /// This SELECT is typically used to populate the staging temp table.
        /// </remarks>
        public const string SelectIncompleteSourceRows = @"
SELECT *
FROM [dbo].[epicsProduction_Test]
WHERE completed = 0
ORDER BY pressnum, productionOrder;";

        /// <summary>
        /// Creates the temporary staging table used to hold source EPICS production rows for the current session.
        /// </summary>
        /// <remarks>
        /// The temp table created is named #SourceEpicsProduction and includes the following columns:
        /// - pressNum: INT
        /// - die: NVARCHAR(50)
        /// - productionOrder: INT
        /// - status: INT
        /// - totalQuantity: INT
        /// - quantityInBaskets: INT
        /// - temper: NVARCHAR(50)
        /// - length: FLOAT
        /// - linearDencity: FLOAT
        /// - profileSpacing: FLOAT
        /// - doubleLength: BIT
        /// - inComb: BIT
        /// - onNextBasket: BIT
        /// - onNextLayer: BIT
        /// - scheduleDate: DATETIME
        /// - scheduleShift: NVARCHAR(50)
        /// - soNum: NVARCHAR(100)
        /// - isVirtual: BIT
        /// - billetsNo: INT
        /// - billetLength: FLOAT
        /// - billetButtLength: FLOAT
        /// - scrapFrontLength: FLOAT
        /// - scrapRearLength: FLOAT
        /// - runOutLength: FLOAT
        /// - dieMultiplicity: INT
        /// - baskets: INT
        ///
        /// Populate this table before calling the update/insert scripts in the same connection.
        /// </remarks>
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
        /// Updates existing rows in the target table ([StackPlan].[dbo].[epicsProduction2]) by joining
        /// to the temporary staging table (#SourceEpicsProduction) on the die and soNum columns.
        /// </summary>
        /// <remarks>
        /// Behavior highlights:
        /// - Maps source columns into target columns (pressNum, productionOrder, quantities, dimensions, flags, etc.).
        /// - Uses ISNULL to provide defaults for <c>totalQuantity</c> (defaults to 1) and <c>quantityInBaskets</c> (defaults to 0).
        /// - Casts <c>scheduleDate</c> from datetime to date, dropping the time component.
        /// - Sets <c>status</c> to 2 when <c>quantityInBaskets >= totalQuantity</c>, otherwise uses the source status.
        /// </remarks>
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
        /// Inserts rows from the staging table that are missing in the target table.
        /// </summary>
        /// <remarks>
        /// - Inserts all mapped columns into [StackPlan].[dbo].[epicsProduction2].
        /// - Applies the same defaulting and status calculation used in updates:
        ///   * <c>totalQuantity</c> defaults to 1 when NULL.
        ///   * <c>quantityInBaskets</c> defaults to 0 when NULL.
        ///   * Sets <c>status</c> to 2 if <c>quantityInBaskets >= totalQuantity</c>.
        /// - Uses a LEFT JOIN/WHERE target.soNum IS NULL to find missing rows.
        /// </remarks>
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
        /// Sets the <c>needsupdate</c> flag on the admin user account (login = 'admin').
        /// </summary>
        /// <remarks>
        /// - Useful to signal the application/UI that user-level data needs refresh after a sync.
        /// - Execute in the StackPlan database context.
        /// </remarks>
        public const string MarkAdminNeedsUpdate = @"
UPDATE [StackPlan].[dbo].[users]
SET needsupdate = 1
WHERE login = 'admin';";
    }
}
