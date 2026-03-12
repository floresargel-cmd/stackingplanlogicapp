namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script templates for layer summary operations including data retrieval and persistence.
    /// </summary>
    public static class LayerSummarySqlScripts
    {
        /// <summary>
        /// SQL query template that retrieves grouped layer data from the APEX database.
        /// Groups layers by basket_id and layer, calculates total pieces, and assigns sequential numbering per basket.
        /// </summary>
        /// <remarks>
        /// This query performs the following operations:
        /// <list type="number">
        /// <item><description>Groups layer records by layer and basket_id, aggregating piece counts</description></item>
        /// <item><description>Assigns sequential row numbers (Ln_basket) within each basket partition</description></item>
        /// <item><description>Returns results ordered by id in descending order</description></item>
        /// </list>
        /// <para>
        /// Template parameter {0} should be replaced with the server name.
        /// </para>
        /// <para>
        /// SQL Parameters:
        /// <list type="bullet">
        /// <item><term>@sawjob</term><description>The saw job identifier to filter layer records</description></item>
        /// <item><term>@sonum</term><description>Sales order number to include in results</description></item>
        /// <item><term>@dienumber</term><description>Die number to include in results</description></item>
        /// </list>
        /// </para>
        /// </remarks>
        public const string SelectGroupedLayersTemplate = @"
WITH LayerGrouped AS
(
    SELECT
        MAX(id) AS id,
        layer,
        basket_id,
        SUM(pcs) AS total_pcs
    FROM [{0}].[APEX].[dbo].[LAYER]
    WHERE saw_job_id = @sawjob
    GROUP BY layer, basket_id
),
Numbered AS
(
    SELECT
        *,
        (ROW_NUMBER() OVER (PARTITION BY basket_id ORDER BY layer) - 1) AS Ln_basket,
        @sonum AS sonum,
        @dienumber AS dienumber
    FROM LayerGrouped
)
SELECT
    sonum,
    dienumber,
    id,
    layer,
    basket_id,
    total_pcs,
    Ln_basket
FROM Numbered
ORDER BY id DESC;";

        /// <summary>
        /// SQL script that performs an upsert operation on the LayerSummary table.
        /// Updates existing records or inserts new records based on composite key matching.
        /// </summary>
        /// <remarks>
        /// The script checks for existing records using a composite key (sonum, dienumber, basket_id, Ln_basket).
        /// If a matching record exists, it updates the record; otherwise, it inserts a new record.
        /// <para>
        /// SQL Parameters:
        /// <list type="bullet">
        /// <item><term>@sonum</term><description>Sales order number (part of composite key)</description></item>
        /// <item><term>@dienumber</term><description>Die number (part of composite key)</description></item>
        /// <item><term>@basket_id</term><description>Basket identifier (part of composite key)</description></item>
        /// <item><term>@ln_basket</term><description>Layer number within basket (part of composite key)</description></item>
        /// <item><term>@total_pcs</term><description>Total piece count for the layer</description></item>
        /// <item><term>@id</term><description>Layer identifier</description></item>
        /// <item><term>@layer</term><description>Layer value</description></item>
        /// <item><term>@sawjob</term><description>Saw job identifier</description></item>
        /// <item><term>@pressnum</term><description>Press number</description></item>
        /// </list>
        /// </para>
        /// </remarks>
        public const string UpsertLayerSummary = @"
IF EXISTS
(
    SELECT 1
    FROM [StackPlan].[dbo].[LayerSummary]
    WHERE sonum = @sonum
      AND dienumber = @dienumber
      AND basket_id = @basket_id
      AND Ln_basket = @ln_basket
)
BEGIN
    UPDATE [StackPlan].[dbo].[LayerSummary]
    SET total_pcs = @total_pcs,
        id = @id,
        layer = @layer,
        sawjob = @sawjob,
        pressnum = @pressnum
    WHERE sonum = @sonum
      AND dienumber = @dienumber
      AND basket_id = @basket_id
      AND Ln_basket = @ln_basket
END
ELSE
BEGIN
    INSERT INTO [StackPlan].[dbo].[LayerSummary]
    (
        sonum,
        dienumber,
        id,
        layer,
        basket_id,
        total_pcs,
        Ln_basket,
        sawjob,
        pressnum
    )
    VALUES
    (
        @sonum,
        @dienumber,
        @id,
        @layer,
        @basket_id,
        @total_pcs,
        @ln_basket,
        @sawjob,
        @pressnum
    )
END";
    }
}
