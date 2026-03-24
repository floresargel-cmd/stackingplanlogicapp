namespace StackPlan.Domain.Constants
{
    public static class BasketProductionSqlScripts
    {
        public const string SelectBasketPcsSumTemplate = @"
SELECT SUM(ISNULL(PCS, 0))
FROM [{0}].[APEX].[dbo].[LAYER]
WHERE BASKET_ID = @basketId
  AND SAW_JOB_ID = @layerID;";

        public const string UpdateProductionFromBasket = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET totalQuantity = @sumPCS,
    quantityInBaskets = 0,
    status = 0
WHERE sonum = @sonum
  AND DIE = @die
  AND pressNum = @pressNum;";

        public const string UpdatePriorStatuses = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET status = 5
WHERE pressNum = @pressNum
  AND productionOrder < @ppos;";
    }
}
