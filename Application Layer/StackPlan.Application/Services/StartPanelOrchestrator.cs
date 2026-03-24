using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Domain.Constants;
using System;

namespace StackPlan.Application.Services
{
    public sealed class StartPanelOrchestrator : IStartPanelOrchestrator
    {
        private readonly ISawJobStatusService _sawJobStatusService;
        private readonly IWorkOrderLookupService _workOrderLookupService;

        public StartPanelOrchestrator(
            ISawJobStatusService sawJobStatusService,
            IWorkOrderLookupService workOrderLookupService) {
            _sawJobStatusService = sawJobStatusService ?? throw new ArgumentNullException(nameof(sawJobStatusService));
            _workOrderLookupService = workOrderLookupService ?? throw new ArgumentNullException(nameof(workOrderLookupService));
        }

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
