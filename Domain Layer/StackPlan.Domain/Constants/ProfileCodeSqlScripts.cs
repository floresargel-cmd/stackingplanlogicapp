namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides constant SQL script strings for operations related to the <c>profileCode</c> table.
    /// </summary>
    public static class ProfileCodeSqlScripts
    {
        /// <summary>
        /// SQL script to update fields in the <c>profileCode</c> table based on values from the related <c>die</c> table.
        /// <para>
        /// Updates the following fields for matching dies:
        /// <list type="bullet">
        /// <item><description><c>inComb</c>: Set to 1 if <c>UserAlpha14</c> is 'H', otherwise 0.</description></item>
        /// <item><description><c>angle</c>: Set to <c>UserNumeric7</c> or 0 if null.</description></item>
        /// <item><description><c>interProfileSpace</c>: Set to <c>UserNumeric9</c> or 0 if null.</description></item>
        /// <item><description><c>multiplicity</c>: Set to <c>UserNumeric10</c> or 1 if null.</description></item>
        /// </list>
        /// The update is performed for dies whose <c>DieNum</c> matches any of the provided parameters <c>@die1</c> or <c>@die2</c>.
        /// </para>
        /// </summary>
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
