import PptxGenJS from 'pptxgenjs';

const pptx = new PptxGenJS();
pptx.layout = 'LAYOUT_WIDE';
pptx.author = 'PropelIQ Team';
pptx.company = 'PropelIQ';
pptx.subject = 'Client Update - Navigation Bug Fix';
pptx.title = 'Client Update - Staff Navigation Experience Fix';
pptx.lang = 'en-US';

const C = {
  navy: '0B1F3A',
  sky: '0E6BA8',
  mint: 'DAF5F0',
  peach: 'FFE9D6',
  ivory: 'FBFCFE',
  text: '1B263B',
  soft: 'D8E2EF',
  ok: '0F8A5F'
};

function titleBand(slide, t1, t2) {
  slide.background = { color: C.ivory };
  slide.addShape(pptx.ShapeType.rect, { x: 0, y: 0, w: 13.33, h: 0.72, fill: { color: C.navy }, line: { color: C.navy } });
  slide.addText(t1, { x: 0.45, y: 0.13, w: 9.5, h: 0.35, color: 'FFFFFF', bold: true, fontSize: 18 });
  if (t2) {
    slide.addText(t2, { x: 0.45, y: 0.85, w: 12.2, h: 0.3, color: C.text, fontSize: 12 });
  }
}

function chips(slide, labels, x, y) {
  let dx = x;
  for (const label of labels) {
    const w = Math.max(1.3, label.length * 0.09 + 0.7);
    slide.addShape(pptx.ShapeType.roundRect, { x: dx, y, w, h: 0.4, fill: { color: 'E8F2FF' }, line: { color: 'C9DCF7', pt: 1 }, radius: 0.08 });
    slide.addText(label, { x: dx + 0.12, y: y + 0.1, w: w - 0.2, h: 0.22, color: C.sky, fontSize: 11, bold: true, align: 'center' });
    dx += w + 0.15;
  }
}

function bulletBlock(slide, title, items, x, y, w, h, bg) {
  slide.addShape(pptx.ShapeType.roundRect, { x, y, w, h, fill: { color: bg }, line: { color: C.soft, pt: 1 }, radius: 0.06 });
  slide.addText(title, { x: x + 0.25, y: y + 0.2, w: w - 0.4, h: 0.3, fontSize: 16, bold: true, color: C.text });
  const runs = items.map((text) => ({ text, options: { bullet: { indent: 14 } } }));
  slide.addText(runs, { x: x + 0.25, y: y + 0.55, w: w - 0.45, h: h - 0.75, fontSize: 13, color: C.text, breakLine: true, paraSpaceAfterPt: 7, valign: 'top' });
}

{
  const s = pptx.addSlide();
  s.background = { color: C.ivory };
  s.addShape(pptx.ShapeType.roundRect, { x: 0.75, y: 0.95, w: 12.0, h: 5.2, fill: { color: 'FFFFFF' }, line: { color: C.soft, pt: 1 }, radius: 0.08 });
  s.addShape(pptx.ShapeType.rect, { x: 0.75, y: 0.95, w: 12.0, h: 0.2, fill: { color: C.sky }, line: { color: C.sky } });
  s.addText('Client Progress Update', { x: 1.15, y: 1.55, w: 10.7, h: 0.55, fontSize: 34, bold: true, color: C.navy });
  s.addText('Staff Navigation Tabs: Issue Resolved and Validated', { x: 1.15, y: 2.35, w: 10.7, h: 0.4, fontSize: 19, color: C.text });
  chips(s, ['Started', 'Executed', 'Validated'], 1.15, 2.95);
  s.addText('Date: 25 May 2026', { x: 1.15, y: 3.55, w: 3.0, h: 0.25, fontSize: 12, color: '5A667A' });
}

{
  const s = pptx.addSlide();
  titleBand(s, 'What We Started', 'Initial understanding and planned approach');
  bulletBlock(s, 'Problem Statement', [
    'Patient 360 and Code Verification tabs were not functioning as separate clickable destinations for staff users.',
    'Observed behavior led both actions toward dashboard behavior, not distinct patient workflows.'
  ], 0.85, 1.35, 6.0, 4.9, 'F4F9FF');
  bulletBlock(s, 'Planned Resolution', [
    'Use patient context from the active route to compute destination paths.',
    'Keep a safe dashboard fallback for missing context.',
    'Add regression checks specifically for tab href mapping.'
  ], 6.75, 1.35, 5.75, 4.9, 'F8FCF5');
}

{
  const s = pptx.addSlide();
  titleBand(s, 'What We Executed', 'Delivery actions completed');
  bulletBlock(s, 'Code Changes', [
    'Updated PrimaryNav logic to derive patientId from current staff route context.',
    'Mapped Patient 360 and Code Verification to distinct patient-scoped routes.',
    'Retained dashboard fallback for out-of-context navigation safety.'
  ], 0.85, 1.35, 6.0, 4.9, C.mint);
  bulletBlock(s, 'Quality Actions', [
    'Added regression assertions in PrimaryNav tests for staff href values.',
    'Ran focused navigation test command and lint checks.',
    'Documented build observation for unrelated pre-existing TypeScript issues.'
  ], 6.75, 1.35, 5.75, 4.9, C.peach);
}

{
  const s = pptx.addSlide();
  titleBand(s, 'Validation Snapshot', 'Result summary and next steps');
  s.addShape(pptx.ShapeType.roundRect, { x: 0.9, y: 1.45, w: 12.0, h: 3.15, fill: { color: 'FFFFFF' }, line: { color: C.soft, pt: 1 }, radius: 0.06 });
  s.addText('Test Evidence', { x: 1.2, y: 1.8, w: 2.5, h: 0.3, fontSize: 15, bold: true, color: C.navy });
  s.addText('Focused nav test: passed (5/5)   |   Lint: passed   |   Build: unrelated pre-existing TS errors', { x: 1.2, y: 2.2, w: 11.2, h: 0.45, fontSize: 13, color: C.text });
  s.addText('Current Outcome', { x: 1.2, y: 2.95, w: 2.5, h: 0.3, fontSize: 15, bold: true, color: C.ok });
  s.addText('Core bug fix delivered and validated for route mapping behavior.', { x: 1.2, y: 3.35, w: 11.2, h: 0.4, fontSize: 13, color: C.text });

  s.addShape(pptx.ShapeType.roundRect, { x: 0.9, y: 4.95, w: 12.0, h: 1.2, fill: { color: 'EAF7FF' }, line: { color: 'C9DCF7', pt: 1 }, radius: 0.06 });
  s.addText('Recommended next: complete manual click-through verification in staff UI and add route-transition integration test.', { x: 1.2, y: 5.35, w: 11.2, h: 0.35, fontSize: 12, color: C.navy });
}

await pptx.writeFile({ fileName: 'd:/PropelIQ_CK_AB/artifacts/presentations/staff-tabs-fix-client-update-2026-05-25.pptx' });
console.log('PPT generated: artifacts/presentations/staff-tabs-fix-client-update-2026-05-25.pptx');
