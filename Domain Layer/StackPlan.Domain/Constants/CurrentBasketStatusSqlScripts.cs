namespace StackPlan.Domain.Constants
{
    public static class CurrentBasketStatusSqlScripts
    {
        public const string SelectOtherBasketPcsSumTemplate = @"
SELECT SUM(ISNULL(PCS, 0))
FROM [{0}].[APEX].[dbo].[LAYER]
WHERE BASKET_ID <> @currentBasket
  AND SAW_JOB_ID = @layerID;";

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

        public const string UpdatePriorStatusesForCurrentBasket = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET status = 5
WHERE pressNum = @pressNum
  AND productionOrder < @cpos;";
    }
}
