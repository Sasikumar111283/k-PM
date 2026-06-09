import PptxGenJS from 'pptxgenjs';

const pptx = new PptxGenJS();
pptx.layout = 'LAYOUT_WIDE';
pptx.author = 'PropelIQ Team';
pptx.company = 'PropelIQ';
pptx.subject = 'Bug Fix Execution Summary';
pptx.title = 'Staff Tabs Not Clickable - Work Started and Executed';
pptx.lang = 'en-US';
pptx.theme = {
  headFontFace: 'Calibri',
  bodyFontFace: 'Calibri',
  lang: 'en-US'
};

const COLORS = {
  bg: 'F6F8FB',
  dark: '1F2A44',
  accent: '0A84FF',
  good: '1F9D55',
  warn: 'B7791F',
  text: '1F2937',
  soft: 'E5EAF2'
};

function addHeader(slide, title, subtitle) {
  slide.background = { color: COLORS.bg };
  slide.addShape(pptx.ShapeType.rect, { x: 0, y: 0, w: 13.33, h: 0.7, fill: { color: COLORS.dark }, line: { color: COLORS.dark } });
  slide.addText(title, { x: 0.5, y: 0.12, w: 9.5, h: 0.36, color: 'FFFFFF', bold: true, fontSize: 18 });
  if (subtitle) {
    slide.addText(subtitle, { x: 0.5, y: 0.82, w: 12.2, h: 0.35, color: COLORS.text, fontSize: 13, bold: false });
  }
}

function addBullets(slide, items, x, y, w, h, opts = {}) {
  const runs = items.map((text) => ({ text, options: { bullet: { indent: 16 } } }));
  slide.addText(runs, {
    x,
    y,
    w,
    h,
    color: opts.color || COLORS.text,
    fontSize: opts.fontSize || 18,
    breakLine: true,
    paraSpaceAfterPt: 10,
    valign: 'top'
  });
}

{
  const slide = pptx.addSlide();
  slide.background = { color: COLORS.dark };
  slide.addShape(pptx.ShapeType.roundRect, { x: 0.7, y: 1.0, w: 11.9, h: 4.8, fill: { color: 'FFFFFF', transparency: 5 }, line: { color: COLORS.soft, pt: 1 }, radius: 0.08 });
  slide.addText('Bug Fix Execution Presentation', { x: 1.2, y: 1.8, w: 10.9, h: 0.7, bold: true, fontSize: 36, color: COLORS.dark });
  slide.addText('Staff Patient 360 and Code Verification Tabs Not Clickable', { x: 1.2, y: 2.7, w: 10.9, h: 0.7, bold: false, fontSize: 21, color: COLORS.text });
  slide.addText('Date: 25 May 2026', { x: 1.2, y: 3.6, w: 4.0, h: 0.4, fontSize: 14, color: '4B5563' });
  slide.addText('Source: .propel/context/tasks/bug_staff_patient_tabs_not_clickable', { x: 1.2, y: 4.0, w: 10.9, h: 0.5, fontSize: 12, color: '6B7280' });
}

{
  const slide = pptx.addSlide();
  addHeader(slide, '1. What We Started', 'Scope, objective, and planned approach');
  addBullets(slide, [
    'Priority: High. Severity: Major staff navigation workflow regression.',
    'Issue reported: Patient 360 and Code Verification tabs were not clickable/selectable as distinct destinations.',
    'Objective: Ensure each staff tab routes correctly and can be selected as active.',
    'Planned fix: Resolve tab paths dynamically using patient context from current route.',
    'Planned safeguards: Add regression tests to prevent route duplication in future.'
  ], 0.8, 1.4, 12.0, 5.4, { fontSize: 20 });
}

{
  const slide = pptx.addSlide();
  addHeader(slide, '2. Root Cause Analysis', 'Why the tabs failed in production behavior');
  slide.addShape(pptx.ShapeType.roundRect, { x: 0.8, y: 1.35, w: 5.95, h: 4.9, fill: { color: 'FFFFFF' }, line: { color: COLORS.soft, pt: 1 }, radius: 0.06 });
  slide.addShape(pptx.ShapeType.roundRect, { x: 6.58, y: 1.35, w: 5.95, h: 4.9, fill: { color: 'FFFFFF' }, line: { color: COLORS.soft, pt: 1 }, radius: 0.06 });
  slide.addText('Confirmed Trigger', { x: 1.1, y: 1.62, w: 5.2, h: 0.4, bold: true, fontSize: 18, color: COLORS.accent });
  addBullets(slide, [
    'Both staff nav items were mapped to /staff/dashboard.',
    'Links were rendering but pointing to the same route.',
    'No runtime exception, deterministic misrouting.'
  ], 1.1, 2.02, 5.2, 3.8, { fontSize: 15 });
  slide.addText('Rejected Hypotheses', { x: 6.9, y: 1.62, w: 5.2, h: 0.4, bold: true, fontSize: 18, color: COLORS.warn });
  addBullets(slide, [
    'Not a CSS/pointer-events disabled state issue.',
    'Not a role-guard rejection/redirect issue.',
    'Tests previously checked labels/order, not staff href targets.'
  ], 6.9, 2.02, 5.2, 3.8, { fontSize: 15 });
}

{
  const slide = pptx.addSlide();
  addHeader(slide, '3. What We Executed', 'Implementation completed against plan');
  addBullets(slide, [
    'Modified app/src/components/navigation/PrimaryNav.tsx to derive patientId from current staff route context.',
    'Computed distinct paths for Patient 360 and Code Verification with safe dashboard fallback when patient context is missing.',
    'Updated app/src/components/navigation/PrimaryNav.test.tsx with staff href regression assertions.',
    'Executed focused navigation tests and quality checks to validate the fix path-by-path.'
  ], 0.8, 1.45, 12.0, 3.8, { fontSize: 18 });

  slide.addShape(pptx.ShapeType.roundRect, { x: 0.8, y: 4.75, w: 12.0, h: 1.35, fill: { color: 'EAF6EE' }, line: { color: 'CDEAD6', pt: 1 }, radius: 0.05 });
  slide.addText('Execution Status: Core fix and regression tests completed successfully.', { x: 1.1, y: 5.02, w: 11.4, h: 0.5, bold: true, fontSize: 16, color: COLORS.good });
  slide.addText('Note: Full frontend build reported unrelated pre-existing TypeScript issues outside this bug scope.', { x: 1.1, y: 5.45, w: 11.4, h: 0.45, fontSize: 13, color: '2F855A' });
}

{
  const slide = pptx.addSlide();
  addHeader(slide, '4. Validation and Evidence', 'Commands and observed outcomes');
  slide.addShape(pptx.ShapeType.rect, { x: 0.8, y: 1.5, w: 12.0, h: 3.6, fill: { color: 'FFFFFF' }, line: { color: COLORS.soft, pt: 1 } });
  slide.addText('Executed Commands', { x: 1.1, y: 1.8, w: 5.0, h: 0.35, bold: true, fontSize: 16, color: COLORS.dark });
  slide.addText('Outcome', { x: 7.2, y: 1.8, w: 2.0, h: 0.35, bold: true, fontSize: 16, color: COLORS.dark });
  slide.addText('npm.cmd run test -- src/components/navigation/PrimaryNav.test.tsx', { x: 1.1, y: 2.25, w: 5.9, h: 0.35, fontSize: 12, color: COLORS.text });
  slide.addText('Passed (5/5)', { x: 7.2, y: 2.25, w: 3.0, h: 0.35, fontSize: 12, color: COLORS.good, bold: true });
  slide.addText('npm.cmd run lint', { x: 1.1, y: 2.75, w: 5.9, h: 0.35, fontSize: 12, color: COLORS.text });
  slide.addText('Passed', { x: 7.2, y: 2.75, w: 3.0, h: 0.35, fontSize: 12, color: COLORS.good, bold: true });
  slide.addText('npm.cmd run build', { x: 1.1, y: 3.25, w: 5.9, h: 0.35, fontSize: 12, color: COLORS.text });
  slide.addText('Failed (unrelated pre-existing TS errors)', { x: 7.2, y: 3.25, w: 5.2, h: 0.35, fontSize: 12, color: 'C05621', bold: true });

  slide.addShape(pptx.ShapeType.roundRect, { x: 0.8, y: 5.3, w: 12.0, h: 0.8, fill: { color: 'EDF4FF' }, line: { color: 'D6E4FF', pt: 1 }, radius: 0.05 });
  slide.addText('Validation date captured in implementation notes: 2026-05-22', { x: 1.1, y: 5.55, w: 11.4, h: 0.3, fontSize: 12, color: '2C5282' });
}

{
  const slide = pptx.addSlide();
  addHeader(slide, '5. Outcome, Risks, and Next Actions', 'Current status after execution');
  slide.addShape(pptx.ShapeType.roundRect, { x: 0.8, y: 1.45, w: 3.8, h: 4.7, fill: { color: 'EAF6EE' }, line: { color: 'CDEAD6', pt: 1 }, radius: 0.05 });
  slide.addShape(pptx.ShapeType.roundRect, { x: 4.9, y: 1.45, w: 3.8, h: 4.7, fill: { color: 'FFF8E6' }, line: { color: 'F6E3B4', pt: 1 }, radius: 0.05 });
  slide.addShape(pptx.ShapeType.roundRect, { x: 9.0, y: 1.45, w: 3.8, h: 4.7, fill: { color: 'EEF2F7' }, line: { color: 'DCE4EE', pt: 1 }, radius: 0.05 });

  slide.addText('Completed', { x: 1.1, y: 1.78, w: 3.1, h: 0.35, bold: true, fontSize: 16, color: COLORS.good });
  addBullets(slide, [
    'Root cause confirmed',
    'Navigation fix implemented',
    'Regression tests added',
    'Focused tests and lint passed'
  ], 1.1, 2.1, 3.1, 3.6, { fontSize: 13 });

  slide.addText('Residual Risk', { x: 5.2, y: 1.78, w: 3.1, h: 0.35, bold: true, fontSize: 16, color: COLORS.warn });
  addBullets(slide, [
    'End-to-end click-through test still pending',
    'Unrelated build errors remain in other modules'
  ], 5.2, 2.1, 3.1, 3.6, { fontSize: 13 });

  slide.addText('Recommended Next', { x: 9.3, y: 1.78, w: 3.1, h: 0.35, bold: true, fontSize: 16, color: COLORS.dark });
  addBullets(slide, [
    'Run manual staff UI verification',
    'Add route-transition integration test',
    'Address unrelated TS build blockers separately'
  ], 9.3, 2.1, 3.1, 3.6, { fontSize: 13 });
}

await pptx.writeFile({ fileName: 'd:/PropelIQ_CK_AB/artifacts/presentations/staff-tabs-fix-execution-summary-2026-05-25.pptx' });
console.log('PPT generated: artifacts/presentations/staff-tabs-fix-execution-summary-2026-05-25.pptx');
