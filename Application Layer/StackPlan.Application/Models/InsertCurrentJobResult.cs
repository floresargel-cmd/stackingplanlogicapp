namespace StackPlan.Application.Models
{
    public sealed class InsertCurrentJobResult
    {
        public bool Inserted { get; set; }
        public int NewCurrentPosition { get; set; }
    }
}
