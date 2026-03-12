namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for updating length information for sales orders.
    /// </summary>
    /// <remarks>
    /// This service is responsible for updating length data in the epicsProduction2 table 
    /// by querying extrusion length information from linked SQL servers based on sales order numbers.
    /// The update process parses work order information from the sales order number and retrieves 
    /// corresponding extrusion lengths from the V_WORKORDER view on the linked server.
    /// </remarks>
    public interface ILengthUpdateService
    {
        /// <summary>
        /// Updates the length information for a specific sales order number by retrieving data from a linked server.
        /// </summary>
        /// <param name="linkedServerName">The name of the SQL Server linked server to query for extrusion length data.</param>
        /// <param name="soNum">The sales order number to update length information for.</param>
        /// <remarks>
        /// This method updates the <c>length</c> and <c>doubleLength</c> fields in the epicsProduction2 table.
        /// The sales order number is parsed to extract work order item and lot information, which is then used 
        /// to query the V_WORKORDER view on the specified linked server for the extrusion length.
        /// </remarks>
        void UpdateLengthForSoNum(string linkedServerName, string soNum);
    }
}
