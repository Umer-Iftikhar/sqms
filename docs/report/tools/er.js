// Generates the SQMS ER diagram as an HTML page with inline SVG (rendered to PNG by Edge).
// Columns, keys and delete rules are taken from the real SqmsDB schema.
const fs = require('fs');

const ROW = 24, HEAD = 34, W = 270;
const tables = {
  Departments: { x: 40, y: 60, cols: [
    ['Id', 'int', 'PK'], ['Name', 'nvarchar(100)', 'UQ'], ['Description', 'nvarchar(500)', 'null']] },
  QueryCategories: { x: 40, y: 760, cols: [
    ['Id', 'int', 'PK'], ['Name', 'nvarchar(100)', 'UQ']] },
  AspNetUsers: { x: 530, y: 40, title: 'AspNetUsers (ApplicationUser)', cols: [
    ['Id', 'nvarchar(450)', 'PK'], ['FullName', 'nvarchar(100)', ''], ['Email / UserName', 'nvarchar(256)', ''],
    ['PasswordHash', 'nvarchar(max)', 'hashed'], ['RegistrationNo', 'nvarchar(30)', ''],
    ['DepartmentId', 'int', 'FK, null'], ['IsActive', 'bit', ''], ['SecurityStamp', 'nvarchar(max)', ''],
    ['... other Identity columns', '', '']] },
  AspNetUserRoles: { x: 960, y: 40, w: 230, cols: [
    ['UserId', 'nvarchar(450)', 'PK, FK'], ['RoleId', 'nvarchar(450)', 'PK, FK']] },
  AspNetRoles: { x: 1250, y: 64, w: 200, cols: [
    ['Id', 'nvarchar(450)', 'PK'], ['Name', 'nvarchar(256)', '']] },
  // FK rows ordered so the relationship lines reach them without crossing.
  Queries: { x: 530, y: 470, cols: [
    ['Id', 'int', 'PK'], ['Title', 'nvarchar(200)', ''], ['Description', 'nvarchar(4000)', ''],
    ['Status', 'int (enum)', ''], ['Priority', 'int (enum)', ''], ['CreatedOn', 'datetime2', ''],
    ['WasReopened', 'bit', ''], ['StudentId', 'nvarchar(450)', 'FK'], ['AssignedStaffId', 'nvarchar(450)', 'FK, null'],
    ['DepartmentId', 'int', 'FK, null'], ['CategoryId', 'int', 'FK']] },
  QueryResponses: { x: 1060, y: 446, cols: [
    ['Id', 'int', 'PK'], ['QueryId', 'int', 'FK'], ['ResponderId', 'nvarchar(450)', 'FK'],
    ['Message', 'nvarchar(4000)', ''], ['IsInternalNote', 'bit', ''], ['CreatedOn', 'datetime2', '']] },
  // Bonus: in-app notifications (migration AddNotifications).
  Notifications: { x: 1060, y: 680, cols: [
    ['Id', 'int', 'PK'], ['UserId', 'nvarchar(450)', 'FK'], ['QueryId', 'int', 'FK'],
    ['Message', 'nvarchar(300)', ''], ['IsRead', 'bit', ''], ['CreatedOn', 'datetime2', '']] },
};

function width(t) { return t.w || W; }
function rowY(t, i) { return t.y + HEAD + i * ROW + ROW / 2; }
function rowIndex(t, name) { return t.cols.findIndex(c => c[0] === name); }
function left(name, col) { const t = tables[name]; return [t.x, rowY(t, rowIndex(t, col))]; }
function right(name, col) { const t = tables[name]; return [t.x + width(t), rowY(t, rowIndex(t, col))]; }

let svg = '';
// ---- relationships (drawn first, so tables cover line ends) ----
// pts: polyline; one/many: where the "1" and "*" markers go; opt: dashed (nullable FK).
// Routed by hand so that no two lines cross.
const rels = [
  { pts: [[310, 106], [420, 106], [420, 206], [530, 206]], opt: true,
    one: [316, 100], many: [516, 200], label: 'staff belong to (optional)', rule: 'Restrict', lx: 330, ly: 238 },
  { pts: [[200, 166], [200, 732], [530, 732]], opt: true,
    one: [206, 184], many: [516, 726], label: 'assigned to (optional)', rule: 'Restrict', lx: 212, ly: 520 },
  { pts: [[310, 806], [450, 806], [450, 756], [530, 756]],
    one: [316, 800], many: [516, 750], label: 'categorises', rule: 'Restrict', lx: 320, ly: 828 },
  { pts: [[740, 290], [740, 470]],
    one: [746, 308], many: [746, 464], label: 'submits (StudentId)', rule: 'Restrict', lx: 748, ly: 380 },
  { pts: [[600, 290], [600, 440], [500, 440], [500, 708], [530, 708]], opt: true,
    one: [606, 308], many: [516, 702], label: 'handles (AssignedStaffId, optional)', rule: 'Restrict', lx: 592, ly: 380, anchor: 'end' },
  { pts: [[800, 516], [1060, 516]],
    one: [806, 508], many: [1046, 508], label: 'has replies', rule: 'Cascade', lx: 860, ly: 538 },
  { pts: [[800, 86], [900, 86], [900, 420], [1195, 420], [1195, 446]],
    one: [906, 104], many: [1201, 440], label: 'writes (ResponderId)', rule: 'Restrict', lx: 910, ly: 300 },
  { pts: [[800, 86], [960, 86]],
    one: [806, 78], many: [944, 78], label: 'has role', rule: 'Cascade', lx: 822, ly: 66, oneLine: true },
  // Notifications (bonus): the user line goes round the right-hand side; it crosses the
  // "writes" line once, at a right angle, away from any marker.
  { pts: [[800, 270], [1440, 270], [1440, 750], [1330, 750]],
    one: [806, 264], many: [1338, 744], label: 'is notified', rule: 'Cascade', lx: 1432, ly: 660, anchor: 'end' },
  { pts: [[800, 560], [960, 560], [960, 774], [1060, 774]],
    one: [806, 554], many: [1046, 768], label: 'notifications about', rule: 'Cascade', lx: 968, ly: 660 },
  { pts: [[1190, 110], [1250, 110]],
    one: [1236, 102], many: [1196, 102] },
];

for (const r of rels) {
  const d = r.pts.map(p => p.join(',')).join(' ');
  svg += `<polyline points="${d}" fill="none" stroke="#475569" stroke-width="1.6" ${r.opt ? 'stroke-dasharray="6 4"' : ''}/>`;
  svg += `<text x="${r.one[0]}" y="${r.one[1]}" class="card">1</text>`;
  svg += `<text x="${r.many[0]}" y="${r.many[1]}" class="card">*</text>`;
  if (r.label) {
    const anchor = r.anchor ? ` text-anchor="${r.anchor}"` : '';
    if (r.oneLine) {
      svg += `<text x="${r.lx}" y="${r.ly}" class="rel"${anchor}>${r.label} <tspan class="rule">(${r.rule})</tspan></text>`;
    } else {
      svg += `<text x="${r.lx}" y="${r.ly}" class="rel"${anchor}>${r.label}</text>`;
      svg += `<text x="${r.lx}" y="${r.ly + 14}" class="rule"${anchor}>on delete: ${r.rule}</text>`;
    }
  }
}

// ---- tables ----
for (const [name, t] of Object.entries(tables)) {
  const w = width(t), h = HEAD + t.cols.length * ROW;
  const identity = name.startsWith('AspNet');
  svg += `<g>`;
  svg += `<rect x="${t.x}" y="${t.y}" width="${w}" height="${h}" rx="6" fill="#ffffff" stroke="${identity ? '#7c3aed' : '#1d4ed8'}" stroke-width="1.6"/>`;
  svg += `<path d="M${t.x} ${t.y + 6} a6 6 0 0 1 6 -6 h${w - 12} a6 6 0 0 1 6 6 v${HEAD - 6} h-${w} z" fill="${identity ? '#7c3aed' : '#1d4ed8'}"/>`;
  svg += `<text x="${t.x + 10}" y="${t.y + 22}" class="title">${t.title || name}</text>`;
  t.cols.forEach((c, i) => {
    const y = t.y + HEAD + i * ROW;
    if (i % 2 === 1) svg += `<rect x="${t.x + 1}" y="${y}" width="${w - 2}" height="${ROW}" fill="#f1f5f9"/>`;
    const key = c[2].includes('PK') ? 'pk' : c[2].includes('FK') ? 'fk' : '';
    svg += `<text x="${t.x + 10}" y="${y + 16}" class="col ${key}">${c[0]}</text>`;
    svg += `<text x="${t.x + w - 10}" y="${y + 16}" class="type" text-anchor="end">${c[1]}${c[2] ? '  ' + c[2] : ''}</text>`;
  });
  svg += `</g>`;
}

// ---- legend ----
svg += `<g transform="translate(40,880)">
  <text x="0" y="0" class="legend-title">Legend</text>
  <rect x="0" y="12" width="14" height="14" fill="#1d4ed8"/><text x="20" y="24" class="legend">SQMS tables</text>
  <rect x="140" y="12" width="14" height="14" fill="#7c3aed"/><text x="160" y="24" class="legend">ASP.NET Core Identity tables</text>
  <line x1="380" y1="19" x2="420" y2="19" stroke="#475569" stroke-width="1.6"/><text x="428" y="24" class="legend">required FK</text>
  <line x1="530" y1="19" x2="570" y2="19" stroke="#475569" stroke-width="1.6" stroke-dasharray="6 4"/><text x="578" y="24" class="legend">optional FK (nullable)</text>
  <text x="760" y="24" class="legend">1 / * = one / many.  PK primary key, FK foreign key, UQ unique index.  Restrict = delete refused while referenced.</text>
</g>`;

const html = `<!doctype html><html><head><meta charset="utf-8"><style>
html,body{margin:0;background:#fff}
svg{font-family:Segoe UI,Arial,sans-serif}
.title{fill:#fff;font-size:15px;font-weight:600}
.col{font-size:13px;fill:#0f172a}
.col.pk{font-weight:700;text-decoration:underline}
.col.fk{fill:#1e40af;font-style:italic}
.type{font-size:11.5px;fill:#64748b}
.card{font-size:15px;font-weight:700;fill:#0f172a}
.rel{font-size:12px;fill:#334155;font-weight:600}
.rule{font-size:11px;fill:#64748b}
.heading{font-size:20px;font-weight:700;fill:#0f172a}
.legend-title{font-size:13px;font-weight:700;fill:#0f172a}
.legend{font-size:12px;fill:#334155}
</style></head><body>
<svg xmlns="http://www.w3.org/2000/svg" width="1480" height="920" viewBox="0 0 1480 920">
<text x="40" y="30" class="heading">SqmsDB: entity-relationship diagram</text>
${svg}
</svg></body></html>`;

fs.writeFileSync(process.argv[2] || 'er.html', html);
console.log('written');
