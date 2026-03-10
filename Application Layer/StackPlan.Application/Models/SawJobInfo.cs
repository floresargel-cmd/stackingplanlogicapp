namespace StackPlan.Application.Models
{
    public sealed class SawJobInfo
    {
        public string Die { get; set; }
        public string SoNum { get; set; }
        public string PcsNum { get; set; }
        public string Temper { get; set; }

        public bool HasData =>
            !string.IsNullOrWhiteSpace(Die) ||
            !string.IsNullOrWhiteSpace(SoNum) ||
            !string.IsNullOrWhiteSpace(PcsNum) ||
            !string.IsNullOrWhiteSpace(Temper);
    }
}
