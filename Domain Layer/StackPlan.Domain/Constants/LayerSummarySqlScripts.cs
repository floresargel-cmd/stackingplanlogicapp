namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for operations related to layer summaries in the StackPlan domain.
    /// </summary>
    public static class LayerSummarySqlScripts
    {
        /// <summary>
        /// SQL template for selecting grouped layer data from the LAYER table.
        /// <para>
        /// This script:
        /// <list type="number">
        /// <item>Groups layers by <c>layer</c> and <c>basket_id</c>, aggregating the maximum <c>id</c> and total pieces (<c>pcs</c>).</item>
        /// <item>Assigns a row number per basket to create a logical layer index (<c>Ln_basket</c>).</item>
        /// <item>Includes <c>sonum</c> and <c>dienumber</c> as parameters for downstream use.</item>
        /// <item>Returns the grouped and numbered results ordered by <c>id</c> descending.</item>
        /// </list>
        /// </para>
        /// <remarks>
        /// The template expects a database name placeholder (<c>{0}</c>) and uses parameters <c>@sawjob</c>, <c>@sonum</c>, and <c>@dienumber</c>.
        /// </remarks>
        /// </summary>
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
        /// SQL script for upserting (update or insert) a record in the <c>LayerSummary</c> table.
        /// <para>
        /// This script:
        /// <list type="number">
        /// <item>Checks if a <c>LayerSummary</c> record exists for the given <c>sonum</c>, <c>dienumber</c>, <c>basket_id</c>, and <c>Ln_basket</c>.</item>
        /// <item>If it exists, updates the record with new values for <c>total_pcs</c>, <c>id</c>, <c>layer</c>, <c>sawjob</c>, and <c>pressnum</c>.</item>
        /// <item>If it does not exist, inserts a new record with the provided values.</item>
        /// </list>
        /// </para>
        /// <remarks>
        /// Uses parameters: <c>@sonum</c>, <c>@dienumber</c>, <c>@basket_id</c>, <c>@ln_basket</c>, <c>@total_pcs</c>, <c>@id</c>, <c>@layer</c>, <c>@sawjob</c>, <c>@pressnum</c>.
        /// </remarks>
        /// </summary>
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
