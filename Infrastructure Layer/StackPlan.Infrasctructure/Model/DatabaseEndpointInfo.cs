namespace StackPlan.Infrasctructure.Model
{
    public sealed class DatabaseEndpointInfo
    {
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public bool IsLinkedServer { get; set; }
    }
}
