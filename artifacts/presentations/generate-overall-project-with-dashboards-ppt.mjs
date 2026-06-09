import PptxGenJS from 'pptxgenjs';

const pptx = new PptxGenJS();
pptx.layout = 'LAYOUT_WIDE';
pptx.author = 'PropelIQ Team';
pptx.company = 'PropelIQ';
pptx.subject = 'Overall Project Presentation with Dashboard Screenshots';
pptx.title = 'PropelIQ Overall Project with Implemented Dashboards';
pptx.lang = 'en-US';

const C = {
  navy: '10243E',
  blue: '0B63A6',
  teal: '0D9488',
  slate: '1F2937',
  gray: '5B6778',
  bg: 'F7FAFC',
  white: 'FFFFFF',
  soft: 'D9E2EC'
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

const adminShot = 'd:/PropelIQ_CK_AB/artifacts/presentations/admin-dashboard-implemented.png';
const staffShot = 'd:/PropelIQ_CK_AB/artifacts/presentations/staff-dashboard-implemented.png';
const patientShot = 'd:/PropelIQ_CK_AB/artifacts/presentations/patient-dashboard-implemented.png';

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
  s.addText('Including implemented dashboard screenshots: Admin, Staff, Patient', {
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
  header(s, 'Project Summary', 'Unified Patient Access and Clinical Intelligence Platform');
  bullets(
    s,
    [
      'Unified platform across booking, intake, staff workflow, and clinical intelligence.',
      'Primary user roles implemented in UX flows: Admin, Staff, and Patient.',
      'Technology base: React + TypeScript frontend and .NET 8 backend with PostgreSQL and operational quality tooling.',
      'Focus: reduce no-show friction, improve staff workflow speed, and increase confidence in patient data verification.'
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
  header(s, 'Admin Dashboard Screenshot', 'Implemented dashboard view used for user and access operations');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.8,
    y: 1.25,
    w: 12.0,
    h: 5.2,
    fill: { color: C.white },
    line: { color: C.soft, pt: 1 },
    radius: 0.06
  });
  s.addImage({ path: adminShot, x: 1.0, y: 1.55, w: 11.6, h: 4.45 });
  s.addText('Admin scope: user management, reminder configuration, audit log, AI reporting', {
    x: 1.0,
    y: 6.05,
    w: 11.6,
    h: 0.25,
    fontSize: 11,
    color: C.gray,
    align: 'center'
  });
}

{
  const s = pptx.addSlide();
  header(s, 'Staff Dashboard Screenshot', 'Implemented dashboard view for day-to-day front desk and clinical support workflow');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.8,
    y: 1.25,
    w: 12.0,
    h: 5.2,
    fill: { color: C.white },
    line: { color: C.soft, pt: 1 },
    radius: 0.06
  });
  s.addImage({ path: staffShot, x: 1.0, y: 1.55, w: 11.6, h: 4.45 });
  s.addText('Staff scope: dashboard, walk-in booking, queue, patient 360, and code verification navigation', {
    x: 1.0,
    y: 6.05,
    w: 11.6,
    h: 0.25,
    fontSize: 11,
    color: C.gray,
    align: 'center'
  });
}

{
  const s = pptx.addSlide();
  header(s, 'Patient Dashboard Screenshot', 'Implemented dashboard view for appointment and intake journey');
  s.addShape(pptx.ShapeType.roundRect, {
    x: 0.8,
    y: 1.25,
    w: 12.0,
    h: 5.2,
    fill: { color: C.white },
    line: { color: C.soft, pt: 1 },
    radius: 0.06
  });
  s.addImage({ path: patientShot, x: 1.0, y: 1.55, w: 11.6, h: 4.45 });
  s.addText('Patient scope: dashboard, booking, appointments, intake, documents, profile, and waitlist', {
    x: 1.0,
    y: 6.05,
    w: 11.6,
    h: 0.25,
    fontSize: 11,
    color: C.gray,
    align: 'center'
  });
}

{
  const s = pptx.addSlide();
  header(s, 'Implementation Notes and Next Steps', 'How these dashboards align to delivery');
  bullets(
    s,
    [
      'Dashboard screenshots are captured from implemented project dashboard wireframe artifacts in the repository.',
      'These role-based dashboards represent core user journeys used in current implementation and validation activities.',
      'Recommended next: attach live environment screenshots for production-readiness reporting once deployment URL is finalized.',
      'Recommended next: include KPI trend panel (booking conversion, queue time, agreement rate) in monthly stakeholder review.'
    ],
    0.9,
    1.45,
    12.0,
    4.8,
    15
  );
}

await pptx.writeFile({
  fileName: 'd:/PropelIQ_CK_AB/artifacts/presentations/propeliq-overall-project-with-dashboard-screenshots-2026-05-25.pptx'
});

console.log('PPT generated: artifacts/presentations/propeliq-overall-project-with-dashboard-screenshots-2026-05-25.pptx');
