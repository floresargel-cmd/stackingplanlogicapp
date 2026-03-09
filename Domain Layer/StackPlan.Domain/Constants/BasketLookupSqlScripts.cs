namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL query templates for retrieving basket and layer information from the APEX database.
    /// All templates use parameterized database names via string formatting.
    /// </summary>
    public static class BasketLookupSqlScripts
    {
        /// <summary>
        /// SQL template to retrieve the most recent basket ID.
        /// </summary>
        /// <remarks>
        /// Returns the highest basket_id value from the basket table, ordered in descending order.
        /// The template parameter {0} should be replaced with the database name.
        /// </remarks>
        public const string SelectLastBasketIdTemplate = @"
            SELECT TOP (1) basket_id
            FROM [{0}].[APEX].[dbo].[basket]
            ORDER BY basket_id DESC;";

        /// <summary>
        /// SQL template to retrieve the most recent completed basket ID.
        /// </summary>
        /// <remarks>
        /// Returns the basket_id of the most recently completed basket (where completed_dt is not null).
        /// Results are ordered by completion date and basket_id in descending order.
        /// The template parameter {0} should be replaced with the database name.
        /// </remarks>
        public const string SelectLastCompletedBasketIdTemplate = @"
            SELECT TOP (1) basket_id
            FROM [{0}].[APEX].[dbo].[basket]
            WHERE completed_dt IS NOT NULL
            ORDER BY completed_dt DESC, basket_id DESC;";

        /// <summary>
        /// SQL template to retrieve the most recent completed layer ID.
        /// </summary>
        /// <remarks>
        /// Returns the layer_id of the most recently completed basket that has an associated layer.
        /// Filters for records where both completed_dt and layer_id are not null.
        /// Results are ordered by completion date and layer_id in descending order.
        /// The template parameter {0} should be replaced with the database name.
        /// </remarks>
        public const string SelectLastCompletedLayerIdTemplate = @"
            SELECT TOP (1) layer_id
            FROM [{0}].[APEX].[dbo].[basket]
            WHERE completed_dt IS NOT NULL
              AND layer_id IS NOT NULL
            ORDER BY completed_dt DESC, layer_id DESC;";

        /// <summary>
        /// SQL template to retrieve the most recent layer ID.
        /// </summary>
        /// <remarks>
        /// Returns the most recent layer_id from baskets that have an associated layer (layer_id is not null).
        /// Results are ordered by basket_id and layer_id in descending order.
        /// The template parameter {0} should be replaced with the database name.
        /// </remarks>
        public const string SelectLastLayerIdTemplate = @"
            SELECT TOP (1) layer_id
            FROM [{0}].[APEX].[dbo].[basket]
            WHERE layer_id IS NOT NULL
            ORDER BY basket_id DESC, layer_id DESC;";
    }
}
