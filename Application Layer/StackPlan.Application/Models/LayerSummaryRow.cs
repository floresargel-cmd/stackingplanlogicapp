namespace StackPlan.Application.Models
{
    public sealed class LayerSummaryRow
    {
        public string SoNum { get; set; }

        public string DieNumber { get; set; }

        public int Id { get; set; }

        public int Layer { get; set; }

        public int BasketId { get; set; }

        public int TotalPcs { get; set; }

        public int LnBasket { get; set; }
    }
}
