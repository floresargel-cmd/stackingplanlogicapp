namespace StackPlan.Application.Models
{
    public sealed class BasketProductionUpdateRequest
    {
        public string PressServerName { get; set; } = string.Empty;

        public string BasketCurrentText { get; set; } = string.Empty;

        public string BasketPreviousText { get; set; } = string.Empty;

        public string PreviousSoNum { get; set; } = string.Empty;

        public string PreviousDieText { get; set; } = string.Empty;

        public string PreviousPositionText { get; set; } = string.Empty;

        public string LayerIdText { get; set; } = string.Empty;

        public int PressNum { get; set; }
    }
}
