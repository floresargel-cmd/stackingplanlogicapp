namespace StackPlan.Application.Models
{
    public sealed class ExtrusionUpsertRequest
    {
        public string SoNum { get; set; }

        public string Die { get; set; }

        public int TotalQuantity { get; set; }

        public int ProductionOrder { get; set; }

        public int PressNum { get; set; }

        public string Temper { get; set; }
    }
}
