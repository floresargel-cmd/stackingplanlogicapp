namespace StackPlan.Domain.Constants
{
    public static class SyncSqlScripts
    {
        public const string SelectOpenProductionTest = @"
			SELECT *
			FROM dbo.epicsProduction_Test
			WHERE completed = 0
			ORDER BY pressnum, productionOrder;";

        public const string CheckEpicsProduction2Exists = @"
			SELECT COUNT(1)
			FROM dbo.epicsProduction2
			WHERE die = @die
			  AND soNum = @soNum;";

        public const string InsertEpicsProduction2 = @"
			INSERT INTO dbo.epicsProduction2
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
			VALUES
			(
				@pressNum,
				@die,
				@productionOrder,
				CASE
					WHEN ISNULL(@quantityInBaskets, 0) >= ISNULL(@totalQuantity, 1) THEN 2
					ELSE @status
				END,
				ISNULL(@totalQuantity, 1),
				ISNULL(@quantityInBaskets, 0),
				@temper,
				@length,
				@linearDencity,
				@profileSpacing,
				@doubleLength,
				@inComb,
				@onNextBasket,
				@onNextLayer,
				CAST(@scheduleDate AS date),
				@scheduleShift,
				@soNum,
				@isVirtual,
				@billetsNo,
				@billetLength,
				@billetButtLength,
				@scrapFrontLength,
				@scrapRearLength,
				@runOutLength,
				@dieMultiplicity,
				@baskets
			);";

        public const string UpdateEpicsProduction2 = @"
				UPDATE dbo.epicsProduction2
				SET
					pressNum = @pressNum,
					productionOrder = @productionOrder,
					totalQuantity = ISNULL(@totalQuantity, 1),
					quantityInBaskets = ISNULL(@quantityInBaskets, 0),
					temper = @temper,
					length = @length,
					linearDencity = @linearDencity,
					profileSpacing = @profileSpacing,
					doubleLength = @doubleLength,
					inComb = @inComb,
					onNextBasket = @onNextBasket,
					onNextLayer = @onNextLayer,
					scheduleDate = CAST(@scheduleDate AS date),
					scheduleShift = @scheduleShift,
					isVirtual = @isVirtual,
					billetsNo = @billetsNo,
					billetLength = @billetLength,
					billetButtLength = @billetButtLength,
					scrapFrontLength = @scrapFrontLength,
					scrapRearLength = @scrapRearLength,
					runOutLength = @runOutLength,
					dieMultiplicity = @dieMultiplicity,
					baskets = @baskets,
					status = CASE
								WHEN ISNULL(@quantityInBaskets, 0) >= ISNULL(@totalQuantity, 1) THEN 2
								ELSE @status
							 END
				WHERE die = @die
				  AND soNum = @soNum;";

        public const string UpdateAdminNeedsUpdate = @"
			UPDATE dbo.users
			SET needsupdate = 1
			WHERE login = @login;";
    }
}
