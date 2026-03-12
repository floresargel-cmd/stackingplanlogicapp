namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants for updating production status records in the epicsProduction2 table.
    /// </summary>
    /// <remarks>
    /// Status values used in these scripts:
    /// <list type="bullet">
    /// <item><description>0 - Active status</description></item>
    /// <item><description>5 - Completed status</description></item>
    /// </list>
    /// </remarks>
    public static class StatusUpdateSqlScripts
    {
        /// <summary>
        /// Updates all production records with a production order less than the specified value to completed status (5).
        /// </summary>
        /// <remarks>
        /// <para>This script marks all jobs before a specific production order as completed for a given press.</para>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@ppos - Production order number threshold</description></item>
        /// <item><description>@pressnum - Press number to filter records</description></item>
        /// </list>
        /// </remarks>
        public const string UpdateCompletedStatusBeforeProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 5
            WHERE productionOrder < @ppos
              AND pressnum = @pressnum;";

        /// <summary>
        /// Updates all production records with a production order greater than the specified value to active status (0).
        /// </summary>
        /// <remarks>
        /// <para>This script resets jobs after a specific production order to active status for a given press.</para>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@ppos - Production order number threshold</description></item>
        /// <item><description>@pressnum - Press number to filter records</description></item>
        /// </list>
        /// </remarks>
        public const string UpdateActiveStatusAfterProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 0
            WHERE productionOrder > @ppos
              AND pressnum = @pressnum;";

        /// <summary>
        /// Updates a specific production job to completed status (5) when the last basket is empty.
        /// </summary>
        /// <remarks>
        /// <para>This script marks a job as completed based on sales order number, die, and press number.</para>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@sonum - Sales order number</description></item>
        /// <item><description>@die - Die identifier</description></item>
        /// <item><description>@pressnum - Press number to filter records</description></item>
        /// </list>
        /// </remarks>
        public const string UpdateCompletedStatusIfLastBasketEmpty = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 5
            WHERE sonum = @sonum
              AND die = @die
              AND pressnum = @pressnum;";

        /// <summary>
        /// Resets the status of a specific production job to active (0).
        /// </summary>
        /// <remarks>
        /// <para>This script reactivates a specific job based on press number, sales order number, and die.</para>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@pressNum - Press number to filter records</description></item>
        /// <item><description>@sonum - Sales order number</description></item>
        /// <item><description>@die - Die identifier</description></item>
        /// </list>
        /// </remarks>
        public const string ResetStatusForCurrentJob = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 0
            WHERE pressNum = @pressNum
              AND sonum = @sonum
              AND DIE = @die;";
    }
}

