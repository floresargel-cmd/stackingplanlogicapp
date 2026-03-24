namespace StackPlan.Application.Models
{
    public sealed class CurrentJobTemperUpdateRequest
    {
        public string PressServerName { get; set; }

        public int PressNum { get; set; }

        public string SoNum { get; set; }

        public string Die { get; set; }
    }
}
