import PptxGenJS from 'pptxgenjs';

const pptx = new PptxGenJS();
pptx.layout = 'LAYOUT_WIDE';
pptx.author = 'PropelIQ Team';
pptx.company = 'PropelIQ';
pptx.subject = 'Overall Project Presentation';
pptx.title = 'PropelIQ Overall Project Summary';
pptx.lang = 'en-US';

const C = {
  navy: '10243E',
  blue: '0B63A6',
  teal: '0D9488',
  slate: '1F2937',
  gray: '5B6778',
  bg: 'F7FAFC',
  white: 'FFFFFF',
  soft: 'D9E2EC',
  green: '1F9D55',
  amber: 'B7791F'
};

function header(slide, title, subtitle) {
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
    w: 10.5,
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
      color: C.gray
    });
  }
}

function bullets(slide, items, x, y, w, h, fontSize = 14, color = C.slate) {
  const runs = items.map((text) => ({ text, options: { bullet: { indent: 14 } } }));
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
  s.addText('PropelIQ', {
    x: 1.3,
    y: 1.65,
    w: 10.6,
    h: 0.65,
    fontSize: 44,
    bold: true,
    color: C.navy
  });
  s.addText('Overall Project Presentation', {
    x: 1.3,
    y: 2.55,
    w: 10.8,
    h: 0.45,
    fontSize: 24,
    color: C.slate
  });
  s.addText('Unified Patient Access and Clinical Intelligence Platform', {
    x: 1.3,
    y: 3.2,
    w: 10.8,
    h: 0.35,
    fontSize: 14,
    color: C.gray
  });
  s.addText('Date: 25 May 2026', {
    x: 1.3,
    y: 3.8,
    w: 3.2,
    h: 0.3,
    fontSize: 12,
    color: C.gray
  });
}

{
  const s = pptx.addSlide();
  header(s, '1. Executive Overview', 'Business objective and platform value');
  bullets(
    s,
    [
      'Project goal: unify appointment booking and clinical intelligence into one workflow-driven platform.',
      'Primary users: patients, staff (front desk/call center), and admins.',
      'Key business outcomes: reduce no-shows, shorten clinical preparation time, and improve data trust with verifiable patient context.',
      'Phase-1 focus: scheduling, reminders, intake, patient 360 data extraction, and coding support.'
    ],
    0.9,
    1.45,
    12.0,
    4.8,
    17
  );
}

{
  const s = pptx.addSlide();
  header(s, '2. Problem and Opportunity', 'What gap this platform addresses');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.9,
    y: 1.45,
    w: 5.9,
    h: 4.8,
    fill: { color: 'FFF8E8' },
    line: { color: 'F3E2BE', pt: 1 },
    radius: 0.06
  });
  s.addShape(pptx.ShapeType.roundRect, {
    x: 6.95,
    y: 1.45,
    w: 5.95,
    h: 4.8,
    fill: { color: 'ECFDF5' },
    line: { color: 'CDEAD6', pt: 1 },
    radius: 0.06
  });

  s.addText('Current Challenges', {
    x: 1.2,
    y: 1.78,
    w: 5.2,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.amber
  });
  bullets(
    s,
    [
      'Fragmented systems across booking, intake, and clinical records.',
      'High no-show pressure and operational inefficiencies.',
      'Manual extraction burden from unstructured clinical documents.'
    ],
    1.2,
    2.12,
    5.2,
    3.6,
    13
  );

  s.addText('Target Outcomes', {
    x: 7.25,
    y: 1.78,
    w: 5.2,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.green
  });
  bullets(
    s,
    [
      'Frictionless booking with intelligent slot handling and reminders.',
      'Unified patient 360 view for faster staff verification.',
      'Higher trust in coded clinical output through explicit data context.'
    ],
    7.25,
    2.12,
    5.2,
    3.6,
    13
  );
}

{
  const s = pptx.addSlide();
  header(s, '3. Solution Scope (Phase 1)', 'Capabilities represented in this repository and BRD');
  bullets(
    s,
    [
      'Role model: patient, staff, and admin workflows.',
      'Core flows: appointment booking, waitlist, reminders, and intake.',
      'Clinical layer: patient history aggregation, conflict surfacing, and coding support (ICD-10/CPT context).',
      'Staff operations: queue handling and arrival management.',
      'Governance support: audit and reliability runbooks plus quality gates.'
    ],
    0.9,
    1.45,
    12.0,
    4.8,
    16
  );
}

{
  const s = pptx.addSlide();
  header(s, '4. Technology Architecture', 'Frontend, backend, data, and operations stack');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.9,
    y: 1.5,
    w: 3.95,
    h: 4.6,
    fill: { color: 'F2F8FF' },
    line: { color: C.soft, pt: 1 },
    radius: 0.05
  });
  s.addShape(pptx.ShapeType.roundRect, {
    x: 4.95,
    y: 1.5,
    w: 3.95,
    h: 4.6,
    fill: { color: 'F2FCF8' },
    line: { color: C.soft, pt: 1 },
    radius: 0.05
  });
  s.addShape(pptx.ShapeType.roundRect, {
    x: 9.0,
    y: 1.5,
    w: 3.95,
    h: 4.6,
    fill: { color: 'FFF8EC' },
    line: { color: C.soft, pt: 1 },
    radius: 0.05
  });

  s.addText('Frontend', {
    x: 1.2,
    y: 1.82,
    w: 3.2,
    h: 0.3,
    fontSize: 15,
    bold: true,
    color: C.blue
  });
  bullets(
    s,
    [
      'React 18 + TypeScript + Vite',
      'Routing: react-router-dom',
      'Testing: Vitest + Playwright'
    ],
    1.2,
    2.15,
    3.3,
    3.5,
    12
  );

  s.addText('Backend', {
    x: 5.25,
    y: 1.82,
    w: 3.2,
    h: 0.3,
    fontSize: 15,
    bold: true,
    color: C.teal
  });
  bullets(
    s,
    [
      '.NET 8 Web API',
      'EF Core + Npgsql (PostgreSQL)',
      'Hangfire jobs, JWT auth, Serilog',
      'Redis caching support'
    ],
    5.25,
    2.15,
    3.3,
    3.5,
    12
  );

  s.addText('Operations', {
    x: 9.3,
    y: 1.82,
    w: 3.2,
    h: 0.3,
    fontSize: 15,
    bold: true,
    color: C.amber
  });
  bullets(
    s,
    [
      'Runbooks for uptime, security, accessibility, and retention',
      'Tooling for frontend, responsive, accessibility, and security gates',
      'Windows service and publish scripts in repo'
    ],
    9.3,
    2.15,
    3.3,
    3.5,
    12
  );
}

{
  const s = pptx.addSlide();
  header(s, '5. Repository Capability Map', 'Current project structure at a glance');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.9,
    y: 1.45,
    w: 12.0,
    h: 4.85,
    fill: { color: C.white },
    line: { color: C.soft, pt: 1 },
    radius: 0.06
  });
  bullets(
    s,
    [
      'app/src: UI features, pages, routing, security, services, state, and shared components.',
      'src/PropelIQ.Api: API modules, middleware, infrastructure, migrations, and app configuration.',
      'db/migrations: audit-log immutability, trigger guardrail, and indexing scripts.',
      'docs/runbooks: accessibility, frontend quality, security gates, SLA, and audit retention guidance.',
      'tools: automated quality scripts for accessibility, frontend health, responsive behavior, and security checks.'
    ],
    1.2,
    1.85,
    11.4,
    4.2,
    13
  );
}

{
  const s = pptx.addSlide();
  header(s, '6. Quality, Security, and Compliance Posture', 'Controls represented in codebase assets');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.9,
    y: 1.45,
    w: 5.9,
    h: 4.8,
    fill: { color: 'EAF7FF' },
    line: { color: 'D1E6FF', pt: 1 },
    radius: 0.06
  });
  s.addShape(pptx.ShapeType.roundRect, {
    x: 6.95,
    y: 1.45,
    w: 5.95,
    h: 4.8,
    fill: { color: 'EEFBEF' },
    line: { color: 'D4EFD7', pt: 1 },
    radius: 0.06
  });

  s.addText('Controls in Tooling', {
    x: 1.2,
    y: 1.78,
    w: 5.2,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.blue
  });
  bullets(
    s,
    [
      'Accessibility audits and contrast checks.',
      'Responsive breakpoint and touch-target validation.',
      'Frontend quality checks for loading/form/navigation quality.'
    ],
    1.2,
    2.12,
    5.2,
    3.6,
    13
  );

  s.addText('Governance in Docs and DB', {
    x: 7.25,
    y: 1.78,
    w: 5.2,
    h: 0.3,
    fontSize: 16,
    bold: true,
    color: C.green
  });
  bullets(
    s,
    [
      'Runbooks define quality and security gate expectations.',
      'Audit-log migration scripts indicate immutability and indexing strategy.',
      'OWASP-aligned and performance-oriented engineering standards are embedded in repo instructions.'
    ],
    7.25,
    2.12,
    5.2,
    3.6,
    13
  );
}

{
  const s = pptx.addSlide();
  header(s, '7. Delivery Snapshot', 'What is currently in place based on this workspace');
  bullets(
    s,
    [
      'End-to-end project scaffolding exists across frontend, backend, database, and operations.',
      'Task-focused bug-fix workflows are active and documented in .propel context folders.',
      'Automated QA tooling is integrated through npm scripts and dedicated tooling folders.',
      'Deployment packaging artifacts and service scripts are available for environment execution.',
      'Project is positioned for iterative hardening and production-readiness improvements.'
    ],
    0.9,
    1.5,
    12.0,
    4.8,
    16
  );
}

{
  const s = pptx.addSlide();
  header(s, '8. Next 90-Day Focus', 'Recommended execution priorities');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.9,
    y: 1.45,
    w: 3.9,
    h: 4.8,
    fill: { color: 'F2F8FF' },
    line: { color: C.soft, pt: 1 },
    radius: 0.05
  });
  s.addShape(pptx.ShapeType.roundRect, {
    x: 4.95,
    y: 1.45,
    w: 3.9,
    h: 4.8,
    fill: { color: 'F2FCF8' },
    line: { color: C.soft, pt: 1 },
    radius: 0.05
  });
  s.addShape(pptx.ShapeType.roundRect, {
    x: 9.0,
    y: 1.45,
    w: 3.9,
    h: 4.8,
    fill: { color: 'FFF8EC' },
    line: { color: C.soft, pt: 1 },
    radius: 0.05
  });

  s.addText('Stabilize', {
    x: 1.2,
    y: 1.8,
    w: 3.0,
    h: 0.3,
    fontSize: 15,
    bold: true,
    color: C.blue
  });
  bullets(
    s,
    [
      'Close outstanding build and type safety gaps.',
      'Harden critical role-based navigation and clinical workflows.'
    ],
    1.2,
    2.15,
    3.1,
    3.7,
    12
  );

  s.addText('Scale Quality', {
    x: 5.25,
    y: 1.8,
    w: 3.0,
    h: 0.3,
    fontSize: 15,
    bold: true,
    color: C.teal
  });
  bullets(
    s,
    [
      'Expand integration and E2E tests for high-risk journeys.',
      'Automate gate execution and trend reporting.'
    ],
    5.25,
    2.15,
    3.1,
    3.7,
    12
  );

  s.addText('Operationalize', {
    x: 9.3,
    y: 1.8,
    w: 3.0,
    h: 0.3,
    fontSize: 15,
    bold: true,
    color: C.amber
  });
  bullets(
    s,
    [
      'Complete release runbooks and service validation paths.',
      'Align SLA and audit controls with go-live criteria.'
    ],
    9.3,
    2.15,
    3.1,
    3.7,
    12
  );
}

{
  const s = pptx.addSlide();
  s.background = { color: C.navy };
  s.addText('Thank You', {
    x: 4.85,
    y: 2.35,
    w: 3.9,
    h: 0.7,
    fontSize: 44,
    bold: true,
    color: C.white,
    align: 'center'
  });
  s.addText('PropelIQ Overall Project Summary', {
    x: 3.65,
    y: 3.2,
    w: 6.2,
    h: 0.35,
    fontSize: 14,
    color: 'D7E4F3',
    align: 'center'
  });
}

await pptx.writeFile({
  fileName: 'd:/PropelIQ_CK_AB/artifacts/presentations/propeliq-overall-project-summary-2026-05-25.pptx'
});

console.log('PPT generated: artifacts/presentations/propeliq-overall-project-summary-2026-05-25.pptx');
