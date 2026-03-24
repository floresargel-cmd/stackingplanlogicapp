namespace StackPlan.Application.Models
{
    public sealed class StackPlanJobInsertRequest
    {
        public string SoNum { get; set; }

        public string Die { get; set; }

        public int Quantity { get; set; }

        public int ProductionOrder { get; set; }

        public int PressNum { get; set; }
    }
}
