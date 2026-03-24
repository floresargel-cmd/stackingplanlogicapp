namespace StackPlan.Application.Models
{
    public sealed class ExtrusionJobInfo
    {
        public string SoNum { get; set; }

        public string DieName { get; set; }

        public string Quantity { get; set; }

        public string TemperName { get; set; }

        public bool HasData =>
            !string.IsNullOrWhiteSpace(SoNum) ||
            !string.IsNullOrWhiteSpace(DieName) ||
            !string.IsNullOrWhiteSpace(Quantity) ||
            !string.IsNullOrWhiteSpace(TemperName);
    }
}
