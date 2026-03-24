// -------------------------------------------------------------------------------------------------
// <copyright file="StatusUpdateSqlScripts.cs" company="Lorval Capital Management">
//   Copyright (c) Lorval Capital Management. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------------------------
// <summary>
//   Contains constant SQL scripts for updating the status of production records in the
//   [StackPlan].[dbo].[epicsProduction2] table. These scripts are used to set or reset the status
//   of jobs based on production order, press number, sales order, and die.
// </summary>

namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides constant SQL scripts for updating job status in the epicsProduction2 table.
    /// </summary>
    public static class StatusUpdateSqlScripts
    {
        /// <summary>
        /// SQL script to set the status to 'Completed' (5) for all jobs with a production order
        /// less than the specified value and matching press number.
        /// </summary>
        public const string UpdateCompletedStatusBeforeProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 5
            WHERE productionOrder < @ppos
              AND pressnum = @pressnum;";

        /// <summary>
        /// SQL script to set the status to 'Active' (0) for all jobs with a production order
        /// greater than the specified value and matching press number.
        /// </summary>
        public const string UpdateActiveStatusAfterProductionOrder = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 0
            WHERE productionOrder > @ppos
              AND pressnum = @pressnum;";

        /// <summary>
        /// SQL script to set the status to 'Completed' (5) for jobs matching the specified
        /// sales order number, die, and press number. Typically used when the last basket is empty.
        /// </summary>
        public const string UpdateCompletedStatusIfLastBasketEmpty = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 5
            WHERE sonum = @sonum
              AND die = @die
              AND pressnum = @pressnum;";

        /// <summary>
        /// SQL script to reset the status to 'Active' (0) for the current job, identified by
        /// press number, sales order number, and die.
        /// </summary>
        public const string ResetStatusForCurrentJob = @"
            UPDATE [StackPlan].[dbo].[epicsProduction2]
            SET status = 0
            WHERE pressNum = @pressNum
              AND sonum = @sonum
              AND DIE = @die;";
    }
}

