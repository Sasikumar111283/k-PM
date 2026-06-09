import PptxGenJS from 'pptxgenjs';

const pptx = new PptxGenJS();
pptx.layout = 'LAYOUT_WIDE';
pptx.author = 'PropelIQ Team';
pptx.company = 'PropelIQ';
pptx.subject = 'Executive Summary - Bug Fix Execution';
pptx.title = 'Executive Summary - Staff Tabs Bug Fix';
pptx.lang = 'en-US';

const C = {
  bg: 'F4F7FB',
  ink: '14213D',
  accent: '0057B8',
  ok: '11845B',
  warn: '9C5D00',
  muted: '667085'
};

function head(slide, title, subtitle) {
  slide.background = { color: C.bg };
  slide.addShape(pptx.ShapeType.rect, { x: 0, y: 0, w: 13.33, h: 0.65, fill: { color: C.ink }, line: { color: C.ink } });
  slide.addText(title, { x: 0.45, y: 0.1, w: 9.8, h: 0.35, color: 'FFFFFF', fontSize: 17, bold: true });
  if (subtitle) {
    slide.addText(subtitle, { x: 0.45, y: 0.8, w: 12.4, h: 0.3, color: C.muted, fontSize: 12 });
  }
}

function bullets(slide, items, x, y, w, h, size = 16) {
  const runs = items.map((text) => ({ text, options: { bullet: { indent: 14 } } }));
  slide.addText(runs, { x, y, w, h, fontSize: size, color: C.ink, breakLine: true, paraSpaceAfterPt: 8, valign: 'top' });
}

{
  const s = pptx.addSlide();
  s.background = { color: C.ink };
  s.addShape(pptx.ShapeType.roundRect, { x: 0.8, y: 1.0, w: 11.7, h: 5.0, fill: { color: 'FFFFFF' }, line: { color: 'D7DFEA', pt: 1 }, radius: 0.08 });
  s.addText('Executive Summary', { x: 1.2, y: 1.8, w: 10.5, h: 0.55, color: C.ink, bold: true, fontSize: 34 });
  s.addText('Staff Patient 360 and Code Verification Tabs Fix', { x: 1.2, y: 2.55, w: 10.8, h: 0.5, color: '23324D', fontSize: 20 });
  s.addText('Status Date: 25 May 2026', { x: 1.2, y: 3.35, w: 4.2, h: 0.3, color: C.muted, fontSize: 12 });
}

{
  const s = pptx.addSlide();
  head(s, 'Problem and Business Impact', 'What issue was raised and why it mattered');
  bullets(s, [
    'Staff users could not use Patient 360 and Code Verification as distinct navigable tabs.',
    'Both tabs resolved to dashboard behavior, reducing workflow continuity and discoverability.',
    'Priority was set to High with Major impact on staff navigation flow.'
  ], 0.8, 1.4, 12.0, 4.8, 18);
}

{
  const s = pptx.addSlide();
  head(s, 'Execution Summary', 'What was implemented to resolve the issue');
  s.addShape(pptx.ShapeType.roundRect, { x: 0.8, y: 1.45, w: 12.0, h: 4.7, fill: { color: 'FFFFFF' }, line: { color: 'DCE4EE', pt: 1 }, radius: 0.06 });
  bullets(s, [
    'Primary navigation logic updated to derive patient context from current staff route.',
    'Patient 360 and Code Verification now resolve to separate patient-scoped routes.',
    'Dashboard fallback retained when no patient context is present.',
    'Regression assertions added for staff tab href behavior.'
  ], 1.1, 1.9, 11.2, 3.5, 16);
  s.addText('Overall Delivery: Completed', { x: 1.1, y: 5.4, w: 5.5, h: 0.3, color: C.ok, fontSize: 14, bold: true });
}

{
  const s = pptx.addSlide();
  head(s, 'Validation and Risk Position', 'Evidence from execution and outstanding items');
  s.addShape(pptx.ShapeType.roundRect, { x: 0.8, y: 1.45, w: 5.8, h: 4.7, fill: { color: 'EAF6EE' }, line: { color: 'CDEAD6', pt: 1 }, radius: 0.05 });
  s.addShape(pptx.ShapeType.roundRect, { x: 6.75, y: 1.45, w: 6.05, h: 4.7, fill: { color: 'FFF7E8' }, line: { color: 'F2E2B7', pt: 1 }, radius: 0.05 });

  s.addText('Validation Passed', { x: 1.1, y: 1.8, w: 5.0, h: 0.35, color: C.ok, fontSize: 16, bold: true });
  bullets(s, [
    'Focused navigation tests: passed (5/5).',
    'Lint checks: passed.',
    'Fix behavior aligned with expected route mapping.'
  ], 1.1, 2.15, 5.0, 2.9, 13);

  s.addText('Residual Items', { x: 7.05, y: 1.8, w: 5.0, h: 0.35, color: C.warn, fontSize: 16, bold: true });
  bullets(s, [
    'Frontend build shows unrelated pre-existing TypeScript issues outside this scope.',
    'Manual click-through validation remains recommended as final acceptance step.'
  ], 7.05, 2.15, 5.3, 2.9, 13);
}

await pptx.writeFile({ fileName: 'd:/PropelIQ_CK_AB/artifacts/presentations/staff-tabs-fix-executive-summary-2026-05-25.pptx' });
console.log('PPT generated: artifacts/presentations/staff-tabs-fix-executive-summary-2026-05-25.pptx');
