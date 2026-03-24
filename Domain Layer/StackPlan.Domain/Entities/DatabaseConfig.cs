namespace StackPlan.Domain.Entities
{
    public sealed class DatabaseConfig
    {
        public string Name { get; set; }

        public string Server { get; set; }

        public string Database { get; set; }

        public string UserId { get; set; }

        public bool IntegratedSecurity { get; set; }

        public string RawConnectionString { get; set; }
    }
}
