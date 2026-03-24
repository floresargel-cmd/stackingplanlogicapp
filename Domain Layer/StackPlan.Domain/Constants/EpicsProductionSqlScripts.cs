namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides constant values for SQL scripts and stored procedures related to Epics production operations.
    /// </summary>
    public static class EpicsProductionSqlScripts
    {
        /// <summary>
        /// The name of the stored procedure used to insert or update Epics production records in the database.
        /// </summary>
        public const string UpsertEpicsProductionStoredProcedure = "UpsertEpicsProduction";
    }
}
