# Elumatek + StackPlan Timing Test Plan

Application areas:

- StackPlan backend load workflow: `Stackplan_loadtest.sln`
- StackPlan Windows Service timer host: `StackPlan.WindowsService`
- TigerStop / Elumatek cut station: `TigerStopWinFormsTester.sln`

Plan date: 2026-07-03  
Focus: time, latency, schedule drift, stale data risk, and Elumatek/TigerStop handoff timing

## 1. Purpose

This plan verifies that StackPlan data refresh timing is fast and predictable enough for the TigerStop / Elumatek cutting station to use current job, saw, basket, layer, extrusion, temper, and production-order data.

The existing TigerStop technical plan verifies the machine-level Elumatek handshake. This plan adds timing coverage around the upstream StackPlan load process and the downstream cut station behavior.

## 2. Timing Scope

In scope:

- StackPlan auto-run interval and schedule drift.
- StackPlan workflow step duration logging.
- SQL timeout, retry, and lock behavior.
- Windows Service hosted runs.
- Duplicate-run prevention when a previous run is still active.
- Time from source data change to StackPlan availability.
- Time from StackPlan availability to TigerStop queue/cut readiness.
- Elumatek trigger and confirmation timing at the cut station.

Out of scope:

- Physical cut quality.
- Elumatek internal program cycle validation beyond `DCS[0].30` and `DCS[0].31`.
- Full operator usability validation.

## 3. Key Timing Controls

| Area | Setting / behavior | Current default |
| --- | --- | --- |
| StackPlan auto-run interval | `AutoRunIntervalMinutes` | `1` minute |
| StackPlan timer enabled | `EnableAutoRunTimer` | `true` |
| StackPlan workflow evidence | `[WORKFLOW] STEP ## STARTED/COMPLETED` | Logs duration per step |
| StackPlan duplicate-run guard | `_isAutoRunInProgress` / service `_isRunning` | Skip overlapping run |
| StackPlan SQL retry | `SqlRetryMaxRetries` | `3` |
| StackPlan error email cooldown | `ErrorEmailIntervalMinutes` | `120` minutes |
| TigerStop PLC polling | `PlcPollingIntervalMilliseconds` | `3000` ms |
| TigerStop PLC read timeout | `PlcReadTimeoutMilliseconds` | `500` ms |
| TigerStop move-position check | `TigerStopMovePositionCheckIntervalMilliseconds` | `250` ms |
| TigerStop move-position read timeout | `TigerStopMovePositionReadTimeoutMilliseconds` | `500` ms |
| Elumatek trigger | `DCS[0].30` | App writes TRUE when ready to cut |
| Elumatek next-move confirmation | `DCS[0].31` | App waits before next move |
| Elumatek confirmation wait | `Plc2NextMoveReadyTimeoutMilliseconds` in code | `120000` ms |
| Elumatek confirmation poll | `Plc2NextMoveReadyPollMilliseconds` in code | `500` ms |

## 4. Measurement Rules

Use the same clock source for all manual timestamps when possible. If multiple machines are involved, record the workstation clock, PLC engineering-station clock, and SQL Server clock before testing.

Capture these timestamps for each timed test:

- `T0`: source change entered or forced.
- `T1`: StackPlan auto-run tick starts.
- `T2`: StackPlan workflow step that imports/updates the target data starts.
- `T3`: same workflow step completes.
- `T4`: full StackPlan workflow completes.
- `T5`: TigerStop sees the updated queue/job data.
- `T6`: TigerStop reaches target and writes `DCS[0].30 = TRUE`.
- `T7`: Elumatek/PLC writes `DCS[0].31 = TRUE`.
- `T8`: TigerStop accepts confirmation, resets trigger, and permits next move.

Core calculations:

- Source-to-StackPlan latency: `T4 - T0`
- StackPlan schedule drift: `T1 - previous expected tick`
- StackPlan workflow duration: `T4 - T1`
- StackPlan-to-TigerStop readiness: `T5 - T4`
- Cut trigger latency after target reached: `T6 - target-reached timestamp`
- Elumatek confirmation latency: `T7 - T6`
- Next-move release latency: `T8 - T7`

## 5. Baseline Acceptance Targets

These targets are starting acceptance gates. Adjust only after a measured production baseline exists.

| Metric | Target | Fail threshold |
| --- | --- | --- |
| Auto-run starts within configured schedule | <= 10 seconds drift | > 30 seconds drift |
| Workflow run completes before next scheduled run | <= 60 seconds for 1-minute interval | Any overlapping skipped run during normal load |
| Any single StackPlan workflow step | <= 15 seconds unless known heavy step | > 60 seconds or trend worsening |
| Source-to-StackPlan availability | <= 2 minutes | > 5 minutes |
| StackPlan-to-TigerStop readiness | <= 1 PLC polling cycle plus query time | > 15 seconds after StackPlan complete |
| Trigger after TigerStop target verification | <= 1 second | Trigger before verification, or > 5 seconds with no logged reason |
| Elumatek confirmation during normal dry/live cut | Site baseline + 20% | > 120 seconds timeout |
| Next move after `DCS[0].31 TRUE` | <= 1 second plus polling | > 5 seconds with no logged reason |

Safety-critical failures always fail the test regardless of time targets:

- `DCS[0].30` goes TRUE before TigerStop target verification.
- TigerStop moves to a next target before `DCS[0].31` is TRUE.
- Stale StackPlan data causes the wrong current job, rack, layer, temper, extrusion, or quantity to be cut.

## 6. Evidence Package

Collect:

- StackPlan application or Windows Service log for the test window.
- TigerStop log for the test window.
- PLC watch table or trend for `DCS[0]`, especially bits `.30` and `.31`.
- SQL query output proving source and target row timestamps/values.
- Screen recording when validating end-to-end timing.
- Build numbers or source commit IDs for both solutions.

## 7. Test Cases

### TIME-001 - StackPlan Auto-Run Schedule Accuracy

Preconditions:

- `AutoRunIntervalMinutes = 1`.
- `EnableAutoRunTimer = true`.
- StackPlan app or service is running.

Steps:

1. Start a clean log window.
2. Let at least 10 timer ticks occur.
3. Record each `Auto-run timer ticked at yyyy-MM-dd HH:mm:ss` or service workflow start line.
4. Compare each tick to the expected 1-minute cadence.

Expected result:

- No missing tick during idle conditions.
- Each run starts within 10 seconds of the expected minute.
- If a run is still active, the log must clearly show the skip reason.

Evidence:

- StackPlan log excerpt covering all 10 ticks.
- Drift table with expected and actual run time.

### TIME-002 - StackPlan Workflow Duration Baseline

Preconditions:

- Databases are available.
- Normal production-like data volume is present.

Steps:

1. Start a manual auto-run or wait for the service run.
2. Capture every `[WORKFLOW] STEP ## STARTED` and `[WORKFLOW] STEP ## COMPLETED` line.
3. Record each duration and the full run duration.
4. Repeat for three consecutive runs.

Expected result:

- Full run completes before the next configured interval under normal load.
- No unexpected failed step.
- Slowest step is identified and recorded.

Evidence:

- Step-duration table.
- Full-run duration for each of the three runs.

### TIME-003 - Overlap Prevention Under Slow Load

Preconditions:

- Test database or safe test environment.
- A controlled delay can be introduced by SQL load, network throttling, or a test-only blocking transaction.

Steps:

1. Make one StackPlan run last longer than the configured interval.
2. Allow the next timer tick to occur.
3. Observe the duplicate-run guard.
4. Remove the delay and confirm a later run completes.

Expected result:

- A second run does not start while one is active.
- Log shows either `Auto-run skipped because a run is already in progress` or the Windows Service equivalent.
- After the long run ends, future runs resume normally.

Evidence:

- StackPlan log showing long run, skipped overlap, and recovery run.

### TIME-004 - Source Change To StackPlan Availability

Preconditions:

- A known test job, saw job, layer, basket, extrusion, or temper record can be safely changed.
- SQL access is available to source and StackPlan target tables.

Steps:

1. Record `T0` when the source record is changed.
2. Wait for the next StackPlan run.
3. Record the workflow step that updates the relevant data.
4. Query StackPlan target data until the new value is visible.
5. Calculate `T4 - T0`.

Expected result:

- Target data reflects the source change within 2 minutes under normal load.
- No stale target value remains after the workflow completes.

Evidence:

- SQL source value before/after.
- SQL target value after update.
- StackPlan log lines with step duration.

### TIME-005 - StackPlan Availability To TigerStop Readiness

Preconditions:

- TigerStop app is connected to the same data environment.
- StackPlan test data maps to a valid TigerStop queue/job scenario.

Steps:

1. Complete TIME-004 and mark `T4`.
2. Start or refresh TigerStop queue/job processing.
3. Record `T5` when TigerStop displays or selects the updated job/queue data.
4. Confirm rack, dimensions, quantity, side-wood state, and cut type.

Expected result:

- TigerStop sees current StackPlan-backed data within one polling/query cycle plus normal UI processing time.
- The app does not cut against stale data.

Evidence:

- TigerStop log and screen recording.
- SQL target row used by the cut station.

### TIME-006 - End-To-End StackPlan To Elumatek Trigger

Preconditions:

- TIME-004 and TIME-005 pass.
- TigerStop, PLC, and Elumatek/PLC are connected in a safe dry-run or live-test state.
- `DCS[0].31` starts FALSE.

Steps:

1. Create or update a valid source job at `T0`.
2. Let StackPlan load the data.
3. Let TigerStop pick up the updated job.
4. Allow TigerStop to move to the cut target.
5. Record when target verification is logged.
6. Record `T6` when `DCS[0].30` becomes TRUE.

Expected result:

- The Elumatek trigger uses the latest StackPlan data.
- `DCS[0].30` becomes TRUE only after TigerStop target verification.
- Trigger latency after target verification is <= 1 second under normal conditions.

Evidence:

- StackPlan log.
- TigerStop log.
- PLC watch table for `DCS[0].30`.
- SQL proof of the job data used.

### TIME-007 - Elumatek Confirmation And Next-Move Release

Preconditions:

- `DCS[0].30` is TRUE from a valid cut trigger.
- The test can safely hold and release `DCS[0].31`.

Steps:

1. Hold `DCS[0].31 = FALSE` for 10 seconds.
2. Confirm TigerStop does not move.
3. Set or allow `DCS[0].31 = TRUE` and record `T7`.
4. Record `T8` when TigerStop resets trigger and permits the next move.
5. Calculate `T8 - T7`.

Expected result:

- TigerStop remains blocked while `DCS[0].31` is FALSE.
- After `DCS[0].31` is TRUE, next-move release occurs within 1 second plus polling.
- `DCS[0].30` is reset FALSE after confirmation.

Evidence:

- PLC watch table for `DCS[0].30` and `DCS[0].31`.
- TigerStop log lines for awaiting confirmation, confirmation received, and trigger reset.

### TIME-008 - Elumatek Confirmation Timeout Boundary

Preconditions:

- Safe test state where `DCS[0].31` can remain FALSE.

Steps:

1. Start a valid cut and confirm `DCS[0].30 = TRUE`.
2. Keep `DCS[0].31 = FALSE` until the configured 120-second wait boundary.
3. Observe status, log, and movement state.

Expected result:

- No next move occurs while confirmation is missing.
- Status/logs clearly show that the app is waiting for Elumatek confirmation.
- Any timeout or failure behavior is logged with enough detail for controls troubleshooting.

Evidence:

- TigerStop log covering at least 120 seconds.
- PLC watch proving `DCS[0].31` stayed FALSE.

### TIME-009 - Data Freshness During Elumatek Wait

Preconditions:

- TigerStop is awaiting Elumatek confirmation for one cut.
- A newer StackPlan source change can be safely loaded during the wait.

Steps:

1. Trigger a cut and hold `DCS[0].31 = FALSE`.
2. While waiting, allow StackPlan to complete another timed load with updated data for a later job.
3. Release `DCS[0].31`.
4. Confirm TigerStop finishes the current confirmed cut before using any newer data.

Expected result:

- StackPlan refresh does not mutate the in-flight cut target or current job unexpectedly.
- Newer data is considered only after the current Elumatek-confirmed cut state is complete.

Evidence:

- StackPlan run log during the wait.
- TigerStop log around awaiting confirmation and next job selection.
- PLC watch showing trigger/confirmation sequence.

### TIME-010 - Clock And Log Correlation

Preconditions:

- StackPlan app/service, TigerStop app, SQL Server, and PLC watch station are available.

Steps:

1. Record visible system time on each machine or tool.
2. Generate one known event in StackPlan and one known event in TigerStop.
3. Compare timestamps across logs and PLC watch data.
4. Document any offset.

Expected result:

- Timestamp offsets are known before interpreting timing results.
- Any offset greater than 5 seconds is documented in the evidence package.

Evidence:

- Clock-offset notes.
- Log snippets for known events.

## 8. Timing Results Template

| Test ID | Run | T0 | T1 | T4 | T5 | T6 | T7 | T8 | Result | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TIME-001 | | | | | | | | | Pass / Fail | |
| TIME-002 | | | | | | | | | Pass / Fail | |
| TIME-004 | | | | | | | | | Pass / Fail | |
| TIME-006 | | | | | | | | | Pass / Fail | |
| TIME-007 | | | | | | | | | Pass / Fail | |

## 9. Signoff

| Role | Name | Date | Result | Notes |
| --- | --- | --- | --- | --- |
| Software engineering | | | Pass / Fail | |
| Controls engineering | | | Pass / Fail | |
| Maintenance | | | Pass / Fail | |
| Production representative | | | Pass / Fail | |

