namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Holds parameterized SQL script templates used to read and update basket-related
    /// status and quantity fields in the database.
    /// 
    /// Remarks:
    /// - All templates are parameterized; execute them using parameterized commands
    ///   (e.g., <c>SqlCommand</c> with parameters) to avoid SQL injection.
    /// - <see cref="SelectOtherBasketPcsSumTemplate"/> includes a string format
    ///   placeholder (<c>{0}</c>) for the target database name and must be injected
    ///   via <c>string.Format</c> (or equivalent) before executing.
    /// - These scripts target the schema/tables observed in the repository and assume
    ///   the caller handles transactions/connection lifetimes as needed.
    /// </summary>
    public static class CurrentBasketStatusSqlScripts
    {
        /// <summary>
        /// SQL template that returns the sum of <c>PCS</c> for layers that belong to
        /// baskets other than the current basket for a given saw job (layer).
        /// </summary>
        /// <remarks>
        /// - Format placeholder: <c>{0}</c> = database name (e.g., <c>"MyDatabase"</c>).
        /// - Parameters expected by the final command:
        ///   - <c>@currentBasket</c>: basket identifier to exclude from the sum.
        ///   - <c>@layerID</c>: value matched against <c>SAW_JOB_ID</c>.
        /// - The query uses <c>ISNULL(PCS, 0)</c> to treat NULLs as zero.
        /// </remarks>
        public const string SelectOtherBasketPcsSumTemplate = @"
SELECT SUM(ISNULL(PCS, 0))
FROM [{0}].[APEX].[dbo].[LAYER]
WHERE BASKET_ID <> @currentBasket
  AND SAW_JOB_ID = @layerID;";

        /// <summary>
        /// SQL statement that updates the current production row's basket quantity and
        /// resets its status to <c>0</c>.
        /// </summary>
        /// <remarks>
        /// Parameters expected by the command:
        /// - <c>@sumPCS</c>: new value to set into <c>quantityInBaskets</c>.
        /// - <c>@sonum</c>: sales order / unique identifier used in the <c>WHERE</c> clause.
        /// - <c>@die</c>: die identifier used in the <c>WHERE</c> clause.
        /// - <c>@pressNum</c>: press number used in the <c>WHERE</c> clause.
        /// </remarks>
        public const string UpdateCurrentJobBasketStatus = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET quantityInBaskets = @sumPCS,
    status = 0
WHERE sonum = @sonum
  AND die = @die
  AND pressNum = @pressNum;

IF @@ROWCOUNT = 0
BEGIN
    INSERT INTO [StackPlan].[dbo].[epicsProduction2]
    (
        sonum,
        die,
        pressNum,
        quantityInBaskets,
        status
    )
    VALUES
    (
        @sonum,
        @die,
        @pressNum,
        @sumPCS,
        0
    );
END
";

        /// <summary>
        /// SQL statement that marks prior production orders (those with a lower
        /// <c>productionOrder</c> value than the supplied <c>@cpos</c>) for a specific
        /// press by setting their <c>status</c> to <c>5</c>.
        /// </summary>
        /// <remarks>
        /// Parameters expected by the command:
        /// - <c>@pressNum</c>: press number used to scope the update.
        /// - <c>@cpos</c>: current production order position; rows with
        ///   <c>productionOrder &lt; @cpos</c> will be updated.
        /// - The caller is responsible for any transactional consistency needed when
        ///   running this update alongside other updates.
        /// </remarks>
        public const string UpdatePriorStatusesForCurrentBasket = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET status = 5
WHERE pressNum = @pressNum
  AND productionOrder < @cpos;";
    }
}
