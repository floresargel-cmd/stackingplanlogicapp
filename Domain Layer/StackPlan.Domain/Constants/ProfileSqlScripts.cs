namespace StackPlan.Domain.Constants
{
    public static class ProfileSqlScripts
    {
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
