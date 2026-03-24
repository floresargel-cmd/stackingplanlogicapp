namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script constants related to profile operations in the StackPlan domain.
    /// </summary>
    public static class ProfileSqlScripts
    {
        /// <summary>
        /// SQL script to update fields in the [profileCode] table based on values from the [die] table.
        /// <para>
        /// - Sets <c>inComb</c> to 1 if <c>UserAlpha14</c> is 'H', otherwise 0.
        /// - Updates <c>angle</c>, <c>interProfileSpace</c>, and <c>multiplicity</c> using values from the [die] table,
        ///   defaulting to 0 or 1 if the source value is null.
        /// - Joins [profileCode] and [die] on the <c>die</c> and <c>DieNum</c> fields.
        /// </para>
        /// </summary>
        public const string UpdateProfileCodeFromDie = @"
			UPDATE pc
			SET
				pc.inComb = CASE
								WHEN d.UserAlpha14 = 'H' THEN 1
								ELSE 0
							END,
				pc.angle = ISNULL(d.UserNumeric7, 0),
				pc.interProfileSpace = ISNULL(d.UserNumeric9, 0),
				pc.multiplicity = ISNULL(d.UserNumeric10, 1)
			FROM [StackPlan].[dbo].[profileCode] pc
			INNER JOIN [epics].[foy].[die] d
				ON pc.die = TRY_CAST(d.DieNum AS INT);";
    }
}
