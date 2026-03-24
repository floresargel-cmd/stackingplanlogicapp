using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Domain.Constants;
using System;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Orchestrates the retrieval and assembly of job, die, and quantity information
    /// for the Start Panel feature. Utilizes job status and work order lookup services
    /// to build a comprehensive snapshot of the current and previous jobs for two presses.
    /// </summary>
    public sealed class StartPanelOrchestrator : IStartPanelOrchestrator
    {
        private readonly ISawJobStatusService _sawJobStatusService;
        private readonly IWorkOrderLookupService _workOrderLookupService;

        /// <summary>
        /// Initializes a new instance of the <see cref="StartPanelOrchestrator"/> class.
        /// </summary>
        /// <param name="sawJobStatusService">Service for retrieving saw job status information.</param>
        /// <param name="workOrderLookupService">Service for looking up work order details.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if <paramref name="sawJobStatusService"/> or <paramref name="workOrderLookupService"/> is null.
        /// </exception>
        public StartPanelOrchestrator(
            ISawJobStatusService sawJobStatusService,
            IWorkOrderLookupService workOrderLookupService) {
            _sawJobStatusService = sawJobStatusService ?? throw new ArgumentNullException(nameof(sawJobStatusService));
            _workOrderLookupService = workOrderLookupService ?? throw new ArgumentNullException(nameof(workOrderLookupService));
        }

        /// <summary>
        /// Builds a <see cref="StartPanelSnapshot"/> containing the current and previous job numbers,
        /// die numbers, and quantities for both presses.
        /// </summary>
        /// <returns>
        /// A <see cref="StartPanelSnapshot"/> populated with job, die, and quantity data for the Start Panel.
        /// </returns>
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
