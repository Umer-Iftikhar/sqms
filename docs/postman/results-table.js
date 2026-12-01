// Builds the results table (Markdown + HTML) from a Newman JSON export.
// Usage: node docs/postman/results-table.js <newman-run.json> <results-table.md> <results.html>
const fs=require("fs");const [,,inp,md,html]=process.argv;
const r=JSON.parse(fs.readFileSync(inp,"utf8")).run;
const rows=r.executions.map((e,i)=>{
  const it=e.item.name, req=e.request, a=e.assertions||[];
  const path="/"+req.url.path.join("/");
  const exp=(it.match(/\((\d{3})\)\s*$/)||[])[1]||"";
  const pass=a.filter(x=>!x.error).length;
  return {n:i+1,name:it.replace(/\s*\(\d{3}\)\s*$/,""),m:req.method,path,exp,act:e.response.code,t:e.response.responseTime,tests:`${pass}/${a.length}`,ok:pass===a.length&&String(e.response.code)===exp};
});
const s=r.stats, tm=r.timings;
let out=`# SQMS API - Postman collection run results\n\nRun with Newman 6 (Postman's command-line runner) against http://localhost:5253, environment "SQMS Local", 1 iteration.\n\n`;
out+=`| Requests | Assertions | Failed | Duration | Avg response |\n|---|---|---|---|---|\n| ${s.requests.total} | ${s.assertions.total} | ${s.assertions.failed} | ${((tm.completed-tm.started)/1000).toFixed(1)} s | ${Math.round(tm.responseAverage)} ms |\n\n`;
out+=`| # | Request | Method | Endpoint | Expected | Actual | Time (ms) | Tests passed | Result |\n|---|---|---|---|---|---|---|---|---|\n`;
for(const x of rows) out+=`| ${x.n} | ${x.name} | ${x.m} | ${x.path} | ${x.exp} | ${x.act} | ${x.t} | ${x.tests} | ${x.ok?"Pass":"FAIL"} |\n`;
fs.writeFileSync(md,out);
const esc=t=>String(t).replace(/&/g,"&amp;").replace(/</g,"&lt;");
let h=`<!doctype html><meta charset="utf-8"><style>body{font:13px Segoe UI,sans-serif;margin:20px;color:#222}h1{font-size:18px;margin:0 0 4px}p{margin:0 0 12px;color:#555}table{border-collapse:collapse;width:100%}th,td{border:1px solid #ccc;padding:4px 7px;text-align:left}th{background:#f0f0f0}.ok{color:#1a7f37;font-weight:600}.bad{color:#c00;font-weight:700}.sum td{font-size:15px;font-weight:600}</style>
<h1>SQMS API: Postman collection run (Newman)</h1><p>http://localhost:5253 · environment SQMS Local · 1 iteration · ${new Date(tm.started).toLocaleString("en-GB")}</p>
<table class="sum" style="width:auto;margin-bottom:14px"><tr><th>Requests</th><th>Assertions</th><th>Failed</th><th>Duration</th><th>Avg response</th></tr><tr><td>${s.requests.total}</td><td>${s.assertions.total}</td><td class="${s.assertions.failed?"bad":"ok"}">${s.assertions.failed}</td><td>${((tm.completed-tm.started)/1000).toFixed(1)} s</td><td>${Math.round(tm.responseAverage)} ms</td></tr></table>
<table><tr><th>#</th><th>Request</th><th>Method</th><th>Endpoint</th><th>Expected</th><th>Actual</th><th>ms</th><th>Tests</th><th>Result</th></tr>`;
for(const x of rows) h+=`<tr><td>${x.n}</td><td>${esc(x.name)}</td><td>${x.m}</td><td>${esc(x.path)}</td><td>${x.exp}</td><td>${x.act}</td><td>${x.t}</td><td>${x.tests}</td><td class="${x.ok?"ok":"bad"}">${x.ok?"Pass":"FAIL"}</td></tr>`;
fs.writeFileSync(html,h+"</table>");
console.log(rows.filter(x=>!x.ok).length,"mismatches");
