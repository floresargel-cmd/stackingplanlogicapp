using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Domain.Constants;
using System;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Orchestrates the retrieval and aggregation of start panel data from multiple presses.
    /// This class coordinates between saw job status and work order lookup services to build
    /// a comprehensive snapshot of current and previous production data.
    /// </summary>
    public sealed class StartPanelOrchestrator : IStartPanelOrchestrator
    {
        private readonly ISawJobStatusService _sawJobStatusService;
        private readonly IWorkOrderLookupService _workOrderLookupService;

        /// <summary>
        /// Initializes a new instance of the <see cref="StartPanelOrchestrator"/> class.
        /// </summary>
        /// <param name="sawJobStatusService">The service for retrieving saw job status information.</param>
        /// <param name="workOrderLookupService">The service for retrieving work order details.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="sawJobStatusService"/> or <paramref name="workOrderLookupService"/> is null.
        /// </exception>
        public StartPanelOrchestrator(
            ISawJobStatusService sawJobStatusService,
            IWorkOrderLookupService workOrderLookupService) {
            _sawJobStatusService = sawJobStatusService ?? throw new ArgumentNullException(nameof(sawJobStatusService));
            _workOrderLookupService = workOrderLookupService ?? throw new ArgumentNullException(nameof(workOrderLookupService));
        }

        /// <summary>
        /// Builds a complete snapshot of start panel data including current and previous job information
        /// for both Press01 and Press02.
        /// </summary>
        /// <returns>
        /// A <see cref="StartPanelSnapshot"/> containing job numbers, die numbers, and production quantities
        /// for current and previous jobs on both presses.
        /// </returns>
        /// <remarks>
        /// This method aggregates data from multiple sources:
        /// <list type="bullet">
        /// <item><description>Current and previous job numbers from saw job status queries</description></item>
        /// <item><description>Die number prefixes for each job from work order lookups</description></item>
        /// <item><description>Production quantities (piece counts) for each job</description></item>
        /// </list>
        /// Data is retrieved for both SAE01PRESS01 and SAE01PRESS02.
        /// </remarks>
        public StartPanelSnapshot BuildSnapshot() {
            StartPanelSnapshot snapshot = new StartPanelSnapshot
            {
                CurrentJob2 = _sawJobStatusService.GetCurrentJobNumber(SawJobStatusSqlScripts.SelectCurrentSawJobPress02),
                PreviousJob2 = _sawJobStatusService.GetCurrentJobNumber(SawJobStatusSqlScripts.SelectPreviousSawJobPress02),
                CurrentJob1 = _sawJobStatusService.GetCurrentJobNumber(SawJobStatusSqlScripts.SelectCurrentSawJobPress01),
                PreviousJob1 = _sawJobStatusService.GetCurrentJobNumber(SawJobStatusSqlScripts.SelectPreviousSawJobPress01)
            };

            snapshot.CurrentDie1 = _workOrderLookupService.GetDieNumberPrefix(snapshot.CurrentJob1, "SAE01PRESS01");
            snapshot.CurrentDie2 = _workOrderLookupService.GetDieNumberPrefix(snapshot.CurrentJob2, "SAE01PRESS02");
            snapshot.PreviousDie2 = _workOrderLookupService.GetDieNumberPrefix(snapshot.PreviousJob2, "SAE01PRESS02");
            snapshot.PreviousDie1 = _workOrderLookupService.GetDieNumberPrefix(snapshot.PreviousJob1, "SAE01PRESS01");

            snapshot.CurrentQty1 = _workOrderLookupService.GetPcsNum(snapshot.CurrentJob1, "SAE01PRESS01");
            snapshot.PreviousQty1 = _workOrderLookupService.GetPcsNum(snapshot.PreviousJob1, "SAE01PRESS01");
            snapshot.CurrentQty2 = _workOrderLookupService.GetPcsNum(snapshot.CurrentJob2, "SAE01PRESS02");
            snapshot.PreviousQty2 = _workOrderLookupService.GetPcsNum(snapshot.PreviousJob2, "SAE01PRESS02");

            return snapshot;
        }
    }
}
