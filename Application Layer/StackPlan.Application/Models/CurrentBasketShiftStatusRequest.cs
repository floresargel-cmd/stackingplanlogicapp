namespace StackPlan.Application.Models
{
    public sealed class CurrentBasketShiftStatusRequest
    {
        public string PressServerName { get; set; }

        public string CurrentBasketText { get; set; }

        public string PreviousBasketText { get; set; }

        public string CurrentSoNum { get; set; }

        public string CurrentDieText { get; set; }

        public string CurrentPositionText { get; set; }

        public string LayerIdText { get; set; }

        public int PressNum { get; set; }
    }
}
