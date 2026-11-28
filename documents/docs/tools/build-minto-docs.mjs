import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const pages = [
    'start-here', 'product', 'product-overview', 'mvp1', 'mvp2', 'mvp-roadmap',
    'foundation', 'architecture', 'modules-and-apps', 'module-reference', 'app-reference',
    'customer-workflow', 'operations', 'api-contract', 'data-model', 'dispatch', 'flows',
    'starter-flow', 'scaling', 'getting-started', 'run-locally', 'deployment-and-operations',
    'operations-runbook',
    'security', 'testing', 'ui-standards', 'coverage', 'decisions',
    'contributing', 'glossary', 'changelog'
];
const escape = text => text.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const inline = text => escape(text).replace(/`([^`]+)`/g, '<code>$1</code>').replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>').replace(/\[([^\]]+)\]\(([^)]+)\)/g, (_, label, url) => {
    const slug = url.replace('.md', '');
    return pages.includes(slug) ? `<a href="#${slug}">${label}</a>` : `${label} <small>(${url})</small>`;
});
function markdown(text) {
    const lines = text.split(/\r?\n/); let html = '', table = false, list = false, code = null, quote = false;
    for (const line of lines) {
        if (line.startsWith('```')) {
            if (code === null) code = { lang: line.slice(3).trim() || 'text', content: '' };
            else { html += `<pre class="code ${escape(code.lang)}"><code>${escape(code.content)}</code></pre>`; code = null; }
            continue;
        }
        if (code !== null) { code.content += line + '\n'; continue; }
        if (line.startsWith('> ')) {
            if (!quote) { html += '<blockquote>'; quote = true; }
            html += `<p>${inline(line.slice(2))}</p>`; continue;
        }
        if (quote) { html += '</blockquote>'; quote = false; }
        if (line.startsWith('|')) {
            if (/^\|[\s|:-]+\|$/.test(line)) continue;
            const cells = line.slice(1, -1).split('|');
            if (!table) { html += '<div class="table-wrap"><table><thead><tr>' + cells.map(cell => `<th>${inline(cell.trim())}</th>`).join('') + '</tr></thead><tbody>'; table = true; }
            else html += '<tr>' + cells.map(cell => `<td>${inline(cell.trim())}</td>`).join('') + '</tr>';
            continue;
        }
        if (table) { html += '</tbody></table></div>'; table = false; }
        const bullet = line.match(/^(?:- |\d+\. )(.*)/);
        if (bullet) { if (!list) { html += '<ul>'; list = true; } html += `<li>${inline(bullet[1])}</li>`; continue; }
        if (list) { html += '</ul>'; list = false; }
        const heading = line.match(/^(#{1,3}) (.*)/);
        if (heading) html += `<h${heading[1].length}>${inline(heading[2])}</h${heading[1].length}>`;
        else if (line.trim()) html += `<p>${inline(line)}</p>`;
    }
    if (code !== null) html += `<pre class="code ${escape(code.lang)}"><code>${escape(code.content)}</code></pre>`;
    return html + (table ? '</tbody></table></div>' : '') + (list ? '</ul>' : '') + (quote ? '</blockquote>' : '');
}
const sections = pages.map(slug => ({ slug, text: fs.readFileSync(path.join(root, 'documents/docs/source/minto', slug + '.md'), 'utf8') }));
const html = `<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Minto · MVP handbook</title><style>
*{box-sizing:border-box}html{scroll-behavior:smooth}body{margin:0;background:#f5f8f5;color:#193e30;font:16px/1.75 system-ui,sans-serif}aside{position:fixed;inset:0 auto 0 0;width:260px;background:#103c2f;padding:36px 26px;color:white;overflow:auto}.brand{font-size:38px;font-weight:850;letter-spacing:-2px}.tag{font-size:12px;letter-spacing:2px;color:#d9ee97}nav{margin-top:38px}nav a{display:block;color:#d8e9de;text-decoration:none;padding:12px 10px;border-radius:8px;font-size:14px}nav a:hover{background:#ffffff15;color:#d9ee97}main{margin-left:260px;padding:48px;max-width:1450px}.hero{background:#d9ee97;padding:44px;border-radius:24px;margin-bottom:34px}.hero h1{font-size:44px;line-height:1.1;letter-spacing:-2px;margin:14px 0}.hero p{max-width:700px}section{background:white;border:1px solid #dfe9e3;border-radius:22px;padding:36px;margin-bottom:28px;scroll-margin-top:20px}h1{font-size:32px;line-height:1.2;letter-spacing:-1px}h2{font-size:23px;margin-top:32px}h3{font-size:18px}p,li{color:#4b6557}a{color:#157747}code{background:#edf4ec;padding:3px 5px;border-radius:5px;font-size:.9em}pre.code{background:#10291f;color:#e4f2e8;padding:18px;border-radius:12px;overflow:auto;white-space:pre-wrap}pre.code code{background:none;color:inherit;padding:0;font:13px/1.6 ui-monospace,monospace}blockquote{border-left:4px solid #789c52;margin:18px 0;padding:6px 18px;background:#f2f7ed}.table-wrap{overflow:auto}table{border-collapse:collapse;width:100%;font-size:14px;line-height:1.6}td,th{text-align:left;padding:13px;border-bottom:1px solid #dfe9e3;vertical-align:top}th{background:#edf4e9;color:#28513b}td{color:#506759}small{font-size:12px}footer{padding:20px;color:#617a69}.pill{display:inline-block;padding:6px 13px;border:1px solid #789c52;border-radius:99px;font-size:12px;font-weight:700}@media(max-width:800px){aside{position:static;width:auto;padding:24px}nav{display:flex;gap:8px;overflow:auto;margin-top:12px}nav a{white-space:nowrap}main{margin:0;padding:18px}.hero,section{padding:24px}.hero h1{font-size:34px}table{min-width:650px}}@media print{aside{display:none}main{margin:0;padding:0}section{break-before:page;border:0}.hero{background:white}}
</style></head><body><aside><div class="brand">minto.</div><div class="tag">MVP HANDBOOK</div><nav>${sections.map(item => `<a href="#${item.slug}">${escape(item.text.split('\n')[0].replace(/^# /,''))}</a>`).join('')}</nav></aside><main><header class="hero"><span class="pill">PRODUCT · DELIVERY · ENGINEERING</span><h1>Everyday, made fresh.<br>A clear path to a working MVP.</h1><p>The Minto product handbook connects roles, screens, APIs and acceptance evidence. Production integrations are tracked separately from the local grocery pilot.</p><b>Version 1 · 27 November 2026</b></header>${sections.map(item => `<section id="${item.slug}">${markdown(item.text)}</section>`).join('')}<footer>Generated from the Minto Markdown specifications. Rebuild with node documents/docs/tools/build-minto-docs.mjs. Current release truth: docs/requirements-status.md.</footer></main></body></html>`;
for (const target of ['documents/docs/site/minto/index.html', 'frontend/apps/minto/public/docs/index.html']) {
    const output = path.join(root, target); fs.mkdirSync(path.dirname(output), { recursive: true }); fs.writeFileSync(output, html);
}
console.log(`Built Minto MVP handbook from ${sections.length} Markdown specifications.`);
