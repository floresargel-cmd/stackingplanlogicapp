namespace StackPlan.Application.Models
{
    public sealed class LayerSummarySyncRequest
    {
        public int PressNum { get; set; }

        public string CurrentSoNum { get; set; }

        public int CurrentDieNumber { get; set; }

        public int SawJobId { get; set; }
    }
}
