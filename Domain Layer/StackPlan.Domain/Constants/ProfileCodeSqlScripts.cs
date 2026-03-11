namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL scripts for profile code operations in the StackPlan system.
    /// </summary>
    public static class ProfileCodeSqlScripts
    {
        /// <summary>
        /// SQL script to update profile code properties based on die information from the EPICS system.
        /// Updates the inComb, angle, interProfileSpace, and multiplicity fields by joining with the die table.
        /// </summary>
        /// <remarks>
        /// This script performs the following operations:
        /// <list type="bullet">
        /// <item><description>Sets inComb to 1 if UserAlpha14 is 'H', otherwise 0</description></item>
        /// <item><description>Sets angle from UserNumeric7 (defaults to 0 if null)</description></item>
        /// <item><description>Sets interProfileSpace from UserNumeric9 (defaults to 0 if null)</description></item>
        /// <item><description>Sets multiplicity from UserNumeric10 (defaults to 1 if null)</description></item>
        /// </list>
        /// <para>
        /// Parameters:
        /// <list type="table">
        /// <item>
        /// <term>@die1</term>
        /// <description>First die number to filter by</description>
        /// </item>
        /// <item>
        /// <term>@die2</term>
        /// <description>Second die number to filter by</description>
        /// </item>
        /// </list>
        /// </para>
        /// </remarks>
        public const string ApplyDieUpdates = @"
            UPDATE pc
            SET
                pc.inComb = CASE WHEN d.UserAlpha14 = 'H' THEN 1 ELSE 0 END,
                pc.angle = ISNULL(d.UserNumeric7, 0),
                pc.interProfileSpace = ISNULL(d.UserNumeric9, 0),
                pc.multiplicity = ISNULL(d.UserNumeric10, 1)
            FROM [StackPlan].[dbo].[profileCode] pc
            INNER JOIN [epics].[foy].[die] d
                ON pc.die = TRY_CAST(d.DieNum AS INT)
            WHERE TRY_CAST(d.DieNum AS VARCHAR(50)) IN (@die1, @die2);";
    }
}
