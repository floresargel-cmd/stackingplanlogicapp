from docx import Document
from docx.enum.section import WD_ORIENT
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor


OUT = "Elumatek_StackPlan_Timing_Test_Plan.docx"

BLUE = "2E74B5"
DARK_BLUE = "1F4D78"
HEADER_FILL = "E8EEF5"
LIGHT_FILL = "F7F9FC"
BORDER = "B8C6D8"
WHITE = "FFFFFF"


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = tc_pr.find(qn("w:shd"))
    if shd is None:
        shd = OxmlElement("w:shd")
        tc_pr.append(shd)
    shd.set(qn("w:fill"), fill)


def set_cell_margins(cell, top=80, start=120, bottom=80, end=120):
    tc = cell._tc
    tc_pr = tc.get_or_add_tcPr()
    tc_mar = tc_pr.first_child_found_in("w:tcMar")
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for margin_name, value in [("top", top), ("start", start), ("bottom", bottom), ("end", end)]:
        node = tc_mar.find(qn(f"w:{margin_name}"))
        if node is None:
            node = OxmlElement(f"w:{margin_name}")
            tc_mar.append(node)
        node.set(qn("w:w"), str(value))
        node.set(qn("w:type"), "dxa")


def set_table_borders(table, color=BORDER, size="6"):
    tbl_pr = table._tbl.tblPr
    borders = tbl_pr.first_child_found_in("w:tblBorders")
    if borders is None:
        borders = OxmlElement("w:tblBorders")
        tbl_pr.append(borders)
    for edge in ["top", "left", "bottom", "right", "insideH", "insideV"]:
        tag = f"w:{edge}"
        element = borders.find(qn(tag))
        if element is None:
            element = OxmlElement(tag)
            borders.append(element)
        element.set(qn("w:val"), "single")
        element.set(qn("w:sz"), size)
        element.set(qn("w:space"), "0")
        element.set(qn("w:color"), color)


def set_table_widths(table, widths):
    max_width = 9.55
    total_width = sum(widths)
    if total_width > max_width:
        scale = max_width / total_width
        widths = [width * scale for width in widths]

    for row in table.rows:
        for idx, width in enumerate(widths):
            cell = row.cells[idx]
            cell.width = Inches(width)
            tc_pr = cell._tc.get_or_add_tcPr()
            tc_w = tc_pr.first_child_found_in("w:tcW")
            if tc_w is None:
                tc_w = OxmlElement("w:tcW")
                tc_pr.append(tc_w)
            tc_w.set(qn("w:w"), str(int(width * 1440)))
            tc_w.set(qn("w:type"), "dxa")


def style_cell(cell, bold=False, fill=None, align=None, font_size=8.5, color=None):
    if fill:
        set_cell_shading(cell, fill)
    set_cell_margins(cell)
    cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
    for paragraph in cell.paragraphs:
        paragraph.paragraph_format.space_before = Pt(0)
        paragraph.paragraph_format.space_after = Pt(2)
        paragraph.paragraph_format.line_spacing = 1.12
        if align is not None:
            paragraph.alignment = align
        for run in paragraph.runs:
            run.font.name = "Calibri"
            run._element.rPr.rFonts.set(qn("w:ascii"), "Calibri")
            run._element.rPr.rFonts.set(qn("w:hAnsi"), "Calibri")
            run.font.size = Pt(font_size)
            run.bold = bold
            if color:
                run.font.color.rgb = RGBColor.from_string(color)


def add_para(doc, text, style=None, bold=False, size=11, color=None, after=6, align=None):
    p = doc.add_paragraph(style=style)
    p.paragraph_format.space_after = Pt(after)
    p.paragraph_format.line_spacing = 1.25
    if align is not None:
        p.alignment = align
    run = p.add_run(text)
    run.bold = bold
    run.font.name = "Calibri"
    run._element.rPr.rFonts.set(qn("w:ascii"), "Calibri")
    run._element.rPr.rFonts.set(qn("w:hAnsi"), "Calibri")
    run.font.size = Pt(size)
    if color:
        run.font.color.rgb = RGBColor.from_string(color)
    return p


def add_heading(doc, text, level):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(14 if level == 1 else 10)
    p.paragraph_format.space_after = Pt(7 if level == 1 else 5)
    run = p.add_run(text)
    run.bold = True
    run.font.name = "Calibri"
    run._element.rPr.rFonts.set(qn("w:ascii"), "Calibri")
    run._element.rPr.rFonts.set(qn("w:hAnsi"), "Calibri")
    run.font.size = Pt(16 if level == 1 else 13)
    run.font.color.rgb = RGBColor.from_string(BLUE if level == 1 else DARK_BLUE)
    return p


def add_key_value_table(doc, rows, widths=(2.3, 7.7)):
    table = doc.add_table(rows=1, cols=2)
    table.alignment = WD_TABLE_ALIGNMENT.LEFT
    table.autofit = False
    set_table_borders(table)
    hdr = table.rows[0].cells
    hdr[0].text = "Field"
    hdr[1].text = "Details"
    for cell in hdr:
        style_cell(cell, bold=True, fill=HEADER_FILL, font_size=9)
    for label, detail in rows:
        cells = table.add_row().cells
        cells[0].text = label
        cells[1].text = detail
        style_cell(cells[0], bold=True, fill=LIGHT_FILL, font_size=8.5)
        style_cell(cells[1], font_size=8.5)
    set_table_widths(table, widths)
    doc.add_paragraph()
    return table


def add_matrix_table(doc, headers, rows, widths, font_size=7.5):
    table = doc.add_table(rows=1, cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.LEFT
    table.autofit = False
    set_table_borders(table)
    for idx, header in enumerate(headers):
        cell = table.rows[0].cells[idx]
        cell.text = header
        style_cell(cell, bold=True, fill=HEADER_FILL, align=WD_ALIGN_PARAGRAPH.CENTER, font_size=font_size)
    for row in rows:
        cells = table.add_row().cells
        for idx, value in enumerate(row):
            cells[idx].text = value
            align = WD_ALIGN_PARAGRAPH.CENTER if headers[idx] in ["ID", "Pass/Fail", "Sign off", "Run"] or headers[idx].startswith("T") else WD_ALIGN_PARAGRAPH.LEFT
            fill = LIGHT_FILL if idx in [0, len(headers) - 2, len(headers) - 1] else None
            style_cell(cells[idx], fill=fill, align=align, font_size=font_size)
    set_table_widths(table, widths)
    doc.add_paragraph()
    return table


def bullets(items):
    return "\n".join(f"- {item}" for item in items)


def numbered(items):
    return "\n".join(f"{idx}. {item}" for idx, item in enumerate(items, 1))


doc = Document()
section = doc.sections[0]
section.orientation = WD_ORIENT.LANDSCAPE
section.page_width = Inches(11)
section.page_height = Inches(8.5)
section.top_margin = Inches(0.5)
section.bottom_margin = Inches(0.5)
section.left_margin = Inches(0.5)
section.right_margin = Inches(0.5)
section.header_distance = Inches(0.3)
section.footer_distance = Inches(0.3)

styles = doc.styles
styles["Normal"].font.name = "Calibri"
styles["Normal"].font.size = Pt(11)
styles["Normal"].paragraph_format.space_after = Pt(6)
styles["Normal"].paragraph_format.line_spacing = 1.25

header = section.header.paragraphs[0]
header.text = "Elumatek + StackPlan Timing Test Plan"
header.alignment = WD_ALIGN_PARAGRAPH.RIGHT
for run in header.runs:
    run.font.size = Pt(8)
    run.font.color.rgb = RGBColor(100, 100, 100)

footer = section.footer.paragraphs[0]
footer.text = "Pass/Fail and Sign off columns are required for every execution row."
footer.alignment = WD_ALIGN_PARAGRAPH.CENTER
for run in footer.runs:
    run.font.size = Pt(8)
    run.font.color.rgb = RGBColor(100, 100, 100)

title = doc.add_paragraph()
title.paragraph_format.space_after = Pt(4)
title.alignment = WD_ALIGN_PARAGRAPH.LEFT
run = title.add_run("Elumatek + StackPlan Timing Test Plan")
run.bold = True
run.font.name = "Calibri"
run._element.rPr.rFonts.set(qn("w:ascii"), "Calibri")
run._element.rPr.rFonts.set(qn("w:hAnsi"), "Calibri")
run.font.size = Pt(24)
run.font.color.rgb = RGBColor.from_string("0B2545")

add_para(doc, "Tabular validation form for the StackPlan timed load workflow and the TigerStop / Elumatek cut-confirmation handoff.", size=11, color="444444", after=8)

add_key_value_table(
    doc,
    [
        ("Plan date", "2026-07-03"),
        ("Application areas", "Stackplan_loadtest.sln; StackPlan.WindowsService; TigerStopWinFormsTester.sln"),
        ("Primary focus", "Time, latency, schedule drift, stale data risk, and Elumatek/TigerStop handoff timing"),
        ("Required result fields", "Each executable test row includes Pass/Fail and Sign off columns."),
    ],
)

add_heading(doc, "1. Purpose And Scope", 1)
add_key_value_table(
    doc,
    [
        ("Purpose", "Verify that StackPlan data refresh timing is fast and predictable enough for the TigerStop / Elumatek cutting station to use current job, saw, basket, layer, extrusion, temper, and production-order data."),
        ("In scope", bullets([
            "StackPlan auto-run interval and schedule drift.",
            "Workflow step duration logging.",
            "SQL timeout, retry, and lock behavior.",
            "Windows Service hosted runs and duplicate-run prevention.",
            "Source data change to StackPlan availability.",
            "StackPlan availability to TigerStop readiness.",
            "Elumatek trigger and confirmation timing at the cut station.",
        ])),
        ("Out of scope", bullets([
            "Physical cut quality.",
            "Elumatek internal program cycle validation beyond DCS[0].30 and DCS[0].31.",
            "Full operator usability validation.",
        ])),
    ],
)

add_heading(doc, "2. Key Timing Controls", 1)
add_matrix_table(
    doc,
    ["Area", "Setting / behavior", "Current default", "Pass/Fail", "Sign off"],
    [
        ("StackPlan auto-run interval", "AutoRunIntervalMinutes", "1 minute", "", ""),
        ("StackPlan timer enabled", "EnableAutoRunTimer", "true", "", ""),
        ("StackPlan workflow evidence", "[WORKFLOW] STEP ## STARTED/COMPLETED", "Logs duration per step", "", ""),
        ("StackPlan duplicate-run guard", "_isAutoRunInProgress / service _isRunning", "Skip overlapping run", "", ""),
        ("StackPlan SQL retry", "SqlRetryMaxRetries", "3", "", ""),
        ("StackPlan error email cooldown", "ErrorEmailIntervalMinutes", "120 minutes", "", ""),
        ("TigerStop PLC polling", "PlcPollingIntervalMilliseconds", "3000 ms", "", ""),
        ("TigerStop PLC read timeout", "PlcReadTimeoutMilliseconds", "500 ms", "", ""),
        ("TigerStop move-position check", "TigerStopMovePositionCheckIntervalMilliseconds", "250 ms", "", ""),
        ("TigerStop move-position read timeout", "TigerStopMovePositionReadTimeoutMilliseconds", "500 ms", "", ""),
        ("Elumatek trigger", "DCS[0].30", "App writes TRUE when ready to cut", "", ""),
        ("Elumatek next-move confirmation", "DCS[0].31", "App waits before next move", "", ""),
        ("Elumatek confirmation wait", "Plc2NextMoveReadyTimeoutMilliseconds in code", "120000 ms", "", ""),
        ("Elumatek confirmation poll", "Plc2NextMoveReadyPollMilliseconds in code", "500 ms", "", ""),
    ],
    [2.0, 3.0, 2.4, 1.2, 1.4],
)

add_heading(doc, "3. Measurement Rules", 1)
add_matrix_table(
    doc,
    ["Timestamp", "Definition", "Pass/Fail", "Sign off"],
    [
        ("T0", "Source change entered or forced.", "", ""),
        ("T1", "StackPlan auto-run tick starts.", "", ""),
        ("T2", "StackPlan workflow step that imports/updates target data starts.", "", ""),
        ("T3", "Same workflow step completes.", "", ""),
        ("T4", "Full StackPlan workflow completes.", "", ""),
        ("T5", "TigerStop sees the updated queue/job data.", "", ""),
        ("T6", "TigerStop reaches target and writes DCS[0].30 = TRUE.", "", ""),
        ("T7", "Elumatek/PLC writes DCS[0].31 = TRUE.", "", ""),
        ("T8", "TigerStop accepts confirmation, resets trigger, and permits next move.", "", ""),
    ],
    [1.0, 6.4, 1.2, 1.4],
    font_size=8,
)

add_matrix_table(
    doc,
    ["Calculation", "Formula", "Pass/Fail", "Sign off"],
    [
        ("Source-to-StackPlan latency", "T4 - T0", "", ""),
        ("StackPlan schedule drift", "T1 - previous expected tick", "", ""),
        ("StackPlan workflow duration", "T4 - T1", "", ""),
        ("StackPlan-to-TigerStop readiness", "T5 - T4", "", ""),
        ("Cut trigger latency after target reached", "T6 - target-reached timestamp", "", ""),
        ("Elumatek confirmation latency", "T7 - T6", "", ""),
        ("Next-move release latency", "T8 - T7", "", ""),
    ],
    [3.2, 4.2, 1.2, 1.4],
    font_size=8,
)

add_heading(doc, "4. Baseline Acceptance Targets", 1)
add_matrix_table(
    doc,
    ["Metric", "Target", "Fail threshold", "Pass/Fail", "Sign off"],
    [
        ("Auto-run starts within configured schedule", "<= 10 seconds drift", "> 30 seconds drift", "", ""),
        ("Workflow run completes before next scheduled run", "<= 60 seconds for 1-minute interval", "Any overlapping skipped run during normal load", "", ""),
        ("Any single StackPlan workflow step", "<= 15 seconds unless known heavy step", "> 60 seconds or trend worsening", "", ""),
        ("Source-to-StackPlan availability", "<= 2 minutes", "> 5 minutes", "", ""),
        ("StackPlan-to-TigerStop readiness", "<= 1 PLC polling cycle plus query time", "> 15 seconds after StackPlan complete", "", ""),
        ("Trigger after TigerStop target verification", "<= 1 second", "Trigger before verification, or > 5 seconds with no logged reason", "", ""),
        ("Elumatek confirmation during normal dry/live cut", "Site baseline + 20%", "> 120 seconds timeout", "", ""),
        ("Next move after DCS[0].31 TRUE", "<= 1 second plus polling", "> 5 seconds with no logged reason", "", ""),
    ],
    [2.8, 2.6, 2.8, 1.2, 1.4],
    font_size=8,
)

add_heading(doc, "5. Safety-Critical Failures", 1)
add_matrix_table(
    doc,
    ["Critical failure", "Required action", "Pass/Fail", "Sign off"],
    [
        ("DCS[0].30 goes TRUE before TigerStop target verification.", "Fail immediately. Stop testing and preserve logs.", "", ""),
        ("TigerStop moves to a next target before DCS[0].31 is TRUE.", "Fail immediately. Stop testing and preserve PLC trend and application logs.", "", ""),
        ("Stale StackPlan data causes the wrong current job, rack, layer, temper, extrusion, or quantity to be cut.", "Fail immediately. Preserve SQL evidence, StackPlan logs, TigerStop logs, and queue state.", "", ""),
    ],
    [4.0, 3.6, 1.2, 1.4],
    font_size=8,
)

add_heading(doc, "6. Evidence Package", 1)
add_matrix_table(
    doc,
    ["Evidence item", "Required detail", "Pass/Fail", "Sign off"],
    [
        ("StackPlan log", "Application or Windows Service log for the test window.", "", ""),
        ("TigerStop log", "Cut station log for the test window.", "", ""),
        ("PLC watch/trend", "DCS[0], especially bits .30 and .31.", "", ""),
        ("SQL query output", "Source and target row timestamps/values.", "", ""),
        ("Screen recording", "Required for end-to-end timing validation.", "", ""),
        ("Build IDs", "Build numbers or source commit IDs for both solutions.", "", ""),
    ],
    [2.0, 5.6, 1.2, 1.4],
    font_size=8,
)

add_heading(doc, "7. Test Execution Matrix", 1)

test_rows = [
    (
        "TIME-001",
        "StackPlan Auto-Run Schedule Accuracy",
        bullets(["AutoRunIntervalMinutes = 1.", "EnableAutoRunTimer = true.", "StackPlan app or service is running."]),
        numbered(["Start a clean log window.", "Let at least 10 timer ticks occur.", "Record each auto-run timer tick or service workflow start line.", "Compare each tick to the expected 1-minute cadence."]),
        bullets(["No missing tick during idle conditions.", "Each run starts within 10 seconds of the expected minute.", "If a run is still active, the log clearly shows the skip reason."]),
        bullets(["StackPlan log excerpt covering all 10 ticks.", "Drift table with expected and actual run time."]),
    ),
    (
        "TIME-002",
        "StackPlan Workflow Duration Baseline",
        bullets(["Databases are available.", "Normal production-like data volume is present."]),
        numbered(["Start a manual auto-run or wait for the service run.", "Capture every workflow step start and completion line.", "Record each duration and the full run duration.", "Repeat for three consecutive runs."]),
        bullets(["Full run completes before the next configured interval under normal load.", "No unexpected failed step.", "Slowest step is identified and recorded."]),
        bullets(["Step-duration table.", "Full-run duration for each of the three runs."]),
    ),
    (
        "TIME-003",
        "Overlap Prevention Under Slow Load",
        bullets(["Test database or safe test environment.", "A controlled delay can be introduced by SQL load, network throttling, or a test-only blocking transaction."]),
        numbered(["Make one StackPlan run last longer than the configured interval.", "Allow the next timer tick to occur.", "Observe the duplicate-run guard.", "Remove the delay and confirm a later run completes."]),
        bullets(["A second run does not start while one is active.", "Log shows the skip reason.", "After the long run ends, future runs resume normally."]),
        "StackPlan log showing long run, skipped overlap, and recovery run.",
    ),
    (
        "TIME-004",
        "Source Change To StackPlan Availability",
        bullets(["A known test job, saw job, layer, basket, extrusion, or temper record can be safely changed.", "SQL access is available to source and StackPlan target tables."]),
        numbered(["Record T0 when the source record is changed.", "Wait for the next StackPlan run.", "Record the workflow step that updates the relevant data.", "Query StackPlan target data until the new value is visible.", "Calculate T4 - T0."]),
        bullets(["Target data reflects the source change within 2 minutes under normal load.", "No stale target value remains after the workflow completes."]),
        bullets(["SQL source value before/after.", "SQL target value after update.", "StackPlan log lines with step duration."]),
    ),
    (
        "TIME-005",
        "StackPlan Availability To TigerStop Readiness",
        bullets(["TigerStop app is connected to the same data environment.", "StackPlan test data maps to a valid TigerStop queue/job scenario."]),
        numbered(["Complete TIME-004 and mark T4.", "Start or refresh TigerStop queue/job processing.", "Record T5 when TigerStop displays or selects the updated job/queue data.", "Confirm rack, dimensions, quantity, side-wood state, and cut type."]),
        bullets(["TigerStop sees current StackPlan-backed data within one polling/query cycle plus normal UI processing time.", "The app does not cut against stale data."]),
        bullets(["TigerStop log and screen recording.", "SQL target row used by the cut station."]),
    ),
    (
        "TIME-006",
        "End-To-End StackPlan To Elumatek Trigger",
        bullets(["TIME-004 and TIME-005 pass.", "TigerStop, PLC, and Elumatek/PLC are connected in a safe dry-run or live-test state.", "DCS[0].31 starts FALSE."]),
        numbered(["Create or update a valid source job at T0.", "Let StackPlan load the data.", "Let TigerStop pick up the updated job.", "Allow TigerStop to move to the cut target.", "Record when target verification is logged.", "Record T6 when DCS[0].30 becomes TRUE."]),
        bullets(["The Elumatek trigger uses the latest StackPlan data.", "DCS[0].30 becomes TRUE only after TigerStop target verification.", "Trigger latency after target verification is <= 1 second under normal conditions."]),
        bullets(["StackPlan log.", "TigerStop log.", "PLC watch table for DCS[0].30.", "SQL proof of the job data used."]),
    ),
    (
        "TIME-007",
        "Elumatek Confirmation And Next-Move Release",
        bullets(["DCS[0].30 is TRUE from a valid cut trigger.", "The test can safely hold and release DCS[0].31."]),
        numbered(["Hold DCS[0].31 = FALSE for 10 seconds.", "Confirm TigerStop does not move.", "Set or allow DCS[0].31 = TRUE and record T7.", "Record T8 when TigerStop resets trigger and permits the next move.", "Calculate T8 - T7."]),
        bullets(["TigerStop remains blocked while DCS[0].31 is FALSE.", "After DCS[0].31 is TRUE, next-move release occurs within 1 second plus polling.", "DCS[0].30 is reset FALSE after confirmation."]),
        bullets(["PLC watch table for DCS[0].30 and DCS[0].31.", "TigerStop log lines for awaiting confirmation, confirmation received, and trigger reset."]),
    ),
    (
        "TIME-008",
        "Elumatek Confirmation Timeout Boundary",
        "Safe test state where DCS[0].31 can remain FALSE.",
        numbered(["Start a valid cut and confirm DCS[0].30 = TRUE.", "Keep DCS[0].31 = FALSE until the configured 120-second wait boundary.", "Observe status, log, and movement state."]),
        bullets(["No next move occurs while confirmation is missing.", "Status/logs clearly show that the app is waiting for Elumatek confirmation.", "Any timeout or failure behavior is logged with enough detail for controls troubleshooting."]),
        bullets(["TigerStop log covering at least 120 seconds.", "PLC watch proving DCS[0].31 stayed FALSE."]),
    ),
    (
        "TIME-009",
        "Data Freshness During Elumatek Wait",
        bullets(["TigerStop is awaiting Elumatek confirmation for one cut.", "A newer StackPlan source change can be safely loaded during the wait."]),
        numbered(["Trigger a cut and hold DCS[0].31 = FALSE.", "While waiting, allow StackPlan to complete another timed load with updated data for a later job.", "Release DCS[0].31.", "Confirm TigerStop finishes the current confirmed cut before using any newer data."]),
        bullets(["StackPlan refresh does not mutate the in-flight cut target or current job unexpectedly.", "Newer data is considered only after the current Elumatek-confirmed cut state is complete."]),
        bullets(["StackPlan run log during the wait.", "TigerStop log around awaiting confirmation and next job selection.", "PLC watch showing trigger/confirmation sequence."]),
    ),
    (
        "TIME-010",
        "Clock And Log Correlation",
        "StackPlan app/service, TigerStop app, SQL Server, and PLC watch station are available.",
        numbered(["Record visible system time on each machine or tool.", "Generate one known event in StackPlan and one known event in TigerStop.", "Compare timestamps across logs and PLC watch data.", "Document any offset."]),
        bullets(["Timestamp offsets are known before interpreting timing results.", "Any offset greater than 5 seconds is documented in the evidence package."]),
        bullets(["Clock-offset notes.", "Log snippets for known events."]),
    ),
]

add_matrix_table(
    doc,
    ["ID", "Test case", "Preconditions", "Steps", "Expected result", "Evidence", "Pass/Fail", "Sign off"],
    [row + ("", "") for row in test_rows],
    [0.85, 1.5, 1.7, 2.2, 2.0, 1.45, 0.9, 1.0],
    font_size=6.8,
)

doc.add_page_break()
add_heading(doc, "8. Timing Results Template", 1)
add_matrix_table(
    doc,
    ["Test ID", "Run", "T0", "T1", "T4", "T5", "T6", "T7", "T8", "Pass/Fail", "Sign off", "Notes"],
    [
        ("TIME-001", "", "", "", "", "", "", "", "", "", "", ""),
        ("TIME-002", "", "", "", "", "", "", "", "", "", "", ""),
        ("TIME-004", "", "", "", "", "", "", "", "", "", "", ""),
        ("TIME-006", "", "", "", "", "", "", "", "", "", "", ""),
        ("TIME-007", "", "", "", "", "", "", "", "", "", "", ""),
    ],
    [0.8, 0.45, 0.65, 0.65, 0.65, 0.65, 0.65, 0.65, 0.65, 0.9, 1.0, 2.0],
    font_size=7,
)

add_heading(doc, "9. Final Signoff", 1)
add_matrix_table(
    doc,
    ["Role", "Name", "Date", "Pass/Fail", "Sign off", "Notes"],
    [
        ("Software engineering", "", "", "", "", ""),
        ("Controls engineering", "", "", "", "", ""),
        ("Maintenance", "", "", "", "", ""),
        ("Production representative", "", "", "", "", ""),
    ],
    [2.0, 2.0, 1.2, 1.2, 1.4, 2.2],
    font_size=8,
)

doc.save(OUT)
print(OUT)
