import PptxGenJS from 'pptxgenjs';

const pptx = new PptxGenJS();
pptx.layout = 'LAYOUT_WIDE';
pptx.author = 'PropelIQ Team';
pptx.company = 'PropelIQ';
pptx.subject = 'Master Deck - Staff Tabs Bug Fix';
pptx.title = 'Master Deck - Staff Patient Tabs Bug Fix';
pptx.lang = 'en-US';

const C = {
  navy: '12263A',
  blue: '0C63A6',
  teal: '0D9488',
  bg: 'F7FAFC',
  text: '1F2937',
  soft: 'D9E2EC',
  green: '1F9D55',
  amber: 'B7791F',
  white: 'FFFFFF'
};

function banner(slide, title, subtitle) {
  slide.background = { color: C.bg };
  slide.addShape(pptx.ShapeType.rect, {
    x: 0,
    y: 0,
    w: 13.33,
    h: 0.68,
    fill: { color: C.navy },
    line: { color: C.navy }
  });
  slide.addText(title, {
    x: 0.45,
    y: 0.12,
    w: 10.2,
    h: 0.34,
    fontSize: 17,
    bold: true,
    color: C.white
  });
  if (subtitle) {
    slide.addText(subtitle, {
      x: 0.45,
      y: 0.82,
      w: 12.2,
      h: 0.3,
      fontSize: 12,
      color: '5B6778'
    });
  }
}

function bulletList(slide, items, x, y, w, h, fontSize = 14, color = C.text) {
  const runs = items.map((text) => ({
    text,
    options: { bullet: { indent: 14 } }
  }));
  slide.addText(runs, {
    x,
    y,
    w,
    h,
    fontSize,
    color,
    breakLine: true,
    paraSpaceAfterPt: 8,
    valign: 'top'
  });
}

function sectionDivider(label, subtitle, color) {
  const s = pptx.addSlide();
  s.background = { color };
  s.addShape(pptx.ShapeType.roundRect, {
    x: 1.0,
    y: 1.55,
    w: 11.3,
    h: 3.7,
    fill: { color: C.white, transparency: 2 },
    line: { color: C.soft, pt: 1 },
    radius: 0.08
  });
  s.addText(label, {
    x: 1.45,
    y: 2.3,
    w: 10.3,
    h: 0.7,
    fontSize: 38,
    bold: true,
    color: C.navy
  });
  s.addText(subtitle, {
    x: 1.45,
    y: 3.25,
    w: 10.3,
    h: 0.4,
    fontSize: 17,
    color: C.text
  });
}

{
  const s = pptx.addSlide();
  s.background = { color: C.navy };
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.85,
    y: 0.95,
    w: 11.95,
    h: 5.35,
    fill: { color: C.white },
    line: { color: C.soft, pt: 1 },
    radius: 0.09
  });
  s.addText('Master Deck', {
    x: 1.3,
    y: 1.65,
    w: 10.6,
    h: 0.65,
    fontSize: 40,
    bold: true,
    color: C.navy
  });
  s.addText('Staff Patient 360 and Code Verification Tabs Bug Fix', {
    x: 1.3,
    y: 2.55,
    w: 10.8,
    h: 0.45,
    fontSize: 22,
    color: C.text
  });
  s.addText('Sections: Executive Summary | Client Narrative | Technical Appendix', {
    x: 1.3,
    y: 3.25,
    w: 10.8,
    h: 0.35,
    fontSize: 13,
    color: '5B6778'
  });
  s.addText('Date: 25 May 2026', {
    x: 1.3,
    y: 3.85,
    w: 3.4,
    h: 0.3,
    fontSize: 12,
    color: '5B6778'
  });
}

sectionDivider('Executive Summary', 'Business context, delivery status, and risk posture', 'EAF2FF');

{
  const s = pptx.addSlide();
  banner(s, 'Executive: Problem and Impact', 'High priority navigation regression affecting staff workflow');
  bulletList(
    s,
    [
      'Reported issue: Patient 360 and Code Verification tabs were not acting as distinct selectable destinations.',
      'Observed behavior: both entries resolved to dashboard behavior instead of patient-scoped flows.',
      'Business impact: reduced workflow continuity and discoverability for staff clinical review activities.',
      'Priority and severity: High priority, Major staff navigation regression.'
    ],
    0.85,
    1.45,
    12.0,
    4.8,
    17
  );
}

{
  const s = pptx.addSlide();
  banner(s, 'Executive: Delivery and Validation', 'Summary of completed actions and current risk');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.85,
    y: 1.5,
    w: 5.9,
    h: 4.7,
    fill: { color: 'ECFDF3' },
    line: { color: 'CDEAD6', pt: 1 },
    radius: 0.06
  });
  s.addShape(pptx.ShapeType.roundRect, {
    x: 6.9,
    y: 1.5,
    w: 5.95,
    h: 4.7,
    fill: { color: 'FFF8E6' },
    line: { color: 'F4E2BC', pt: 1 },
    radius: 0.06
  });

  s.addText('Completed', {
    x: 1.15,
    y: 1.82,
    w: 5.1,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.green
  });
  bulletList(
    s,
    [
      'Navigation fix implemented in PrimaryNav using patient route context.',
      'Regression href assertions added for staff Patient 360 and Code Verification tabs.',
      'Focused navigation tests passed (5/5).',
      'Lint checks passed.'
    ],
    1.15,
    2.18,
    5.2,
    3.4,
    13
  );

  s.addText('Residual Risk', {
    x: 7.2,
    y: 1.82,
    w: 5.2,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.amber
  });
  bulletList(
    s,
    [
      'Full frontend build reported unrelated pre-existing TypeScript issues outside this bug scope.',
      'Manual click-through route validation is recommended as final acceptance check.'
    ],
    7.2,
    2.18,
    5.3,
    3.4,
    13
  );
}

sectionDivider('Client Narrative', 'What started, what executed, and client-safe outcomes', 'E8FFFB');

{
  const s = pptx.addSlide();
  banner(s, 'Client: What We Started', 'Clear issue framing and planned approach');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.85,
    y: 1.4,
    w: 6.05,
    h: 4.9,
    fill: { color: 'F3F9FF' },
    line: { color: C.soft, pt: 1 },
    radius: 0.06
  });
  s.addShape(pptx.ShapeType.roundRect, {
    x: 7.0,
    y: 1.4,
    w: 5.85,
    h: 4.9,
    fill: { color: 'F2FCF8' },
    line: { color: C.soft, pt: 1 },
    radius: 0.06
  });

  s.addText('Issue Context', {
    x: 1.15,
    y: 1.73,
    w: 5.3,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.text
  });
  bulletList(
    s,
    [
      'Staff users could not use two important tabs as separate navigation actions.',
      'The behavior created confusion and blocked smooth patient-specific workflow progression.'
    ],
    1.15,
    2.08,
    5.4,
    3.6,
    13
  );

  s.addText('Planned Approach', {
    x: 7.3,
    y: 1.73,
    w: 5.1,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.text
  });
  bulletList(
    s,
    [
      'Use route context to compute each tab destination correctly.',
      'Preserve safe fallback behavior when patient context is unavailable.',
      'Add targeted regression tests for tab href mapping.'
    ],
    7.3,
    2.08,
    5.2,
    3.6,
    13
  );
}

{
  const s = pptx.addSlide();
  banner(s, 'Client: What We Executed', 'Delivered work and verification evidence');
  bulletList(
    s,
    [
      'Primary navigation updated to derive patientId from current staff route.',
      'Patient 360 and Code Verification now route to distinct patient-scoped endpoints.',
      'Regression assertions added for expected tab href values.',
      'Validation completed through focused tests and lint checks.',
      'Result: core bug behavior resolved and validated for route mapping logic.'
    ],
    0.9,
    1.45,
    12.0,
    3.6,
    15
  );
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.9,
    y: 5.05,
    w: 12.0,
    h: 1.05,
    fill: { color: 'EAF7FF' },
    line: { color: 'C9DCF7', pt: 1 },
    radius: 0.05
  });
  s.addText('Validation snapshot: tests passed (5/5), lint passed, build note captured for unrelated pre-existing TypeScript errors.', {
    x: 1.2,
    y: 5.4,
    w: 11.3,
    h: 0.35,
    fontSize: 12,
    color: C.navy
  });
}

sectionDivider('Technical Appendix', 'Engineering details, root cause, commands, and next steps', 'FFF4E8');

{
  const s = pptx.addSlide();
  banner(s, 'Appendix: Root Cause and Fix Mechanics', 'Detailed engineering summary');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.85,
    y: 1.4,
    w: 6.0,
    h: 4.9,
    fill: { color: C.white },
    line: { color: C.soft, pt: 1 },
    radius: 0.06
  });
  s.addShape(pptx.ShapeType.roundRect, {
    x: 6.95,
    y: 1.4,
    w: 5.9,
    h: 4.9,
    fill: { color: C.white },
    line: { color: C.soft, pt: 1 },
    radius: 0.06
  });

  s.addText('Root Cause', {
    x: 1.15,
    y: 1.72,
    w: 5.2,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.blue
  });
  bulletList(
    s,
    [
      'Both staff nav items were mapped to /staff/dashboard.',
      'No runtime error; deterministic misrouting due to incorrect nav configuration.',
      'Tests previously focused on labels/order, not href destination behavior.'
    ],
    1.15,
    2.08,
    5.3,
    3.7,
    13
  );

  s.addText('Fix Mechanics', {
    x: 7.25,
    y: 1.72,
    w: 5.1,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.teal
  });
  bulletList(
    s,
    [
      'Extract patientId from current staff route context during nav render.',
      'Compute Patient 360 and Code Verification links dynamically.',
      'Retain dashboard fallback when patient context is absent.'
    ],
    7.25,
    2.08,
    5.1,
    3.7,
    13
  );
}

{
  const s = pptx.addSlide();
  banner(s, 'Appendix: Command Evidence and Follow-up', 'Execution log summary and recommended next actions');
  s.addShape(pptx.ShapeType.rect, {
    x: 0.85,
    y: 1.4,
    w: 12.0,
    h: 3.7,
    fill: { color: C.white },
    line: { color: C.soft, pt: 1 }
  });

  s.addText('Command', {
    x: 1.15,
    y: 1.72,
    w: 5.2,
    h: 0.3,
    fontSize: 14,
    bold: true,
    color: C.navy
  });
  s.addText('Outcome', {
    x: 7.3,
    y: 1.72,
    w: 2.1,
    h: 0.3,
    fontSize: 14,
    bold: true,
    color: C.navy
  });

  s.addText('npm.cmd run test -- src/components/navigation/PrimaryNav.test.tsx', {
    x: 1.15,
    y: 2.2,
    w: 5.9,
    h: 0.28,
    fontSize: 11,
    color: C.text
  });
  s.addText('Passed (5/5)', {
    x: 7.3,
    y: 2.2,
    w: 3.1,
    h: 0.28,
    fontSize: 11,
    bold: true,
    color: C.green
  });

  s.addText('npm.cmd run lint', {
    x: 1.15,
    y: 2.68,
    w: 5.9,
    h: 0.28,
    fontSize: 11,
    color: C.text
  });
  s.addText('Passed', {
    x: 7.3,
    y: 2.68,
    w: 3.1,
    h: 0.28,
    fontSize: 11,
    bold: true,
    color: C.green
  });

  s.addText('npm.cmd run build', {
    x: 1.15,
    y: 3.16,
    w: 5.9,
    h: 0.28,
    fontSize: 11,
    color: C.text
  });
  s.addText('Failed (unrelated pre-existing TypeScript issues)', {
    x: 7.3,
    y: 3.16,
    w: 5.3,
    h: 0.28,
    fontSize: 11,
    bold: true,
    color: 'C05621'
  });

  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.85,
    y: 5.25,
    w: 12.0,
    h: 0.95,
    fill: { color: 'EEF6FF' },
    line: { color: 'D4E6FF', pt: 1 },
    radius: 0.05
  });
  s.addText('Recommended next: manual staff UI click-through verification and route-transition integration test.', {
    x: 1.15,
    y: 5.57,
    w: 11.3,
    h: 0.28,
    fontSize: 12,
    color: C.navy
  });
}

await pptx.writeFile({
  fileName: 'd:/PropelIQ_CK_AB/artifacts/presentations/staff-tabs-fix-master-deck-2026-05-25.pptx'
});

console.log('PPT generated: artifacts/presentations/staff-tabs-fix-master-deck-2026-05-25.pptx');
