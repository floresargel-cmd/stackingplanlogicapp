using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    public interface IStackPlanLookupService
    {
        string GetProductionOrder(string die, string soNum, int pressNum);

        ProductionQuantities GetProductionQuantities(int die, string soNum, int pressNum);

        string GetTemper(string die, string soNum, int pressNum);

        void UpdateTemper(string temper, string soNum, string die, int pressNum);

        bool InsertJobIfMissing(StackPlanJobInsertRequest request);

        void UpdateTotalQuantityIfSingle(
           string currentTotalQuantityText,
           string sawQuantityText,
           string soNum,
           string die,
           int pressNum);

        bool InsertPreviousJobIfMissing(
          bool currentJobExistsInStackPlan,
          bool previousJobExistsInStackPlan,
          string currentPositionText,
          string previousSoNum,
          string previousDie,
          string previousSawQtyText,
          int pressNum);

        InsertCurrentJobResult InsertMissingCurrentJobIfPreviousExists(
         bool previousJobExistsInStackPlan,
         bool currentJobExistsInStackPlan,
         string previousPositionText,
         string currentSoNum,
         string currentDie,
         string currentSawQtyText,
         int pressNum);

        void UpdateOnNextBasketBasedOnTemperGroup(
           string currentSoNum,
           string previousSoNum,
           string die,
           int pressNum,
           string currentTemper,
           string previousTemper);

        void UpdateOrInsertExtrusionJob(ExtrusionUpsertRequest request);
    }
}

