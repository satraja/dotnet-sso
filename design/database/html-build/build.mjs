// Builds ../index.html from ../README.md. Diagrams are embedded as SVG, so the page works offline.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { Marked } from 'marked';

const here = dirname(fileURLToPath(import.meta.url));
const chrome = '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const env = { ...process.env };
if (!env.PUPPETEER_EXECUTABLE_PATH && existsSync(chrome)) env.PUPPETEER_EXECUTABLE_PATH = chrome;

const temp = mkdtempSync(join(tmpdir(), 'db-design-'));
let diagrams = 0;
function renderDiagram(source) {
  const id = `diagram-${++diagrams}`;
  const input = join(temp, `${id}.mmd`);
  const output = join(temp, `${id}.svg`);
  writeFileSync(input, source);
  execFileSync(join(here, 'node_modules/.bin/mmdc'),
    ['-i', input, '-o', output, '-I', id, '-b', 'white', '-q'], { env, stdio: 'inherit' });
  return readFileSync(output, 'utf8').replace(/<\?xml.*?\?>/, '');
}

const plain = (html) => html.replace(/<[^>]+>/g, '');
// Same anchors as GitHub, so links in the Markdown work in both places.
const used = new Map();
function slug(html) {
  const base = plain(html).toLowerCase().replace(/[^\w\- ]/g, '').replace(/ /g, '-');
  const count = used.get(base) ?? 0;
  used.set(base, count + 1);
  return count ? `${base}-${count}` : base;
}
const nav = [];
let title = '';
let lastHeading = '';

const marked = new Marked({
  renderer: {
    heading({ tokens, depth }) {
      const html = this.parser.parseInline(tokens);
      const id = slug(html);
      lastHeading = plain(html);
      if (depth === 1) title = lastHeading;
      else if (depth <= 3 && id !== 'contents') nav.push({ id, depth, html });
      return `<h${depth} id="${id}">${html}</h${depth}>\n`;
    },
    code({ text, lang }) {
      if (lang === 'mermaid')
        return `<figure role="group" aria-label="Diagram: ${lastHeading}">${renderDiagram(text)}</figure>\n`;
      const escaped = text.replace(/&/g, '&amp;').replace(/</g, '&lt;');
      return `<pre tabindex="0"><code>${escaped}</code></pre>\n`;
    },
  },
  hooks: {
    postprocess: (html) => html
      .replaceAll('<table>', '<div class="table" tabindex="0"><table>')
      .replaceAll('</table>', '</table></div>'),
  },
});

try {
  // The sidebar replaces the Markdown's own contents list.
  const markdown = readFileSync(join(here, '../README.md'), 'utf8')
    .replace(/## Contents\n[\s\S]*?(?=\n## )/, '');
  const body = marked.parse(markdown);
  const links = nav.map((n) => `<a class="d${n.depth}" href="#${n.id}">${n.html}</a>`).join('\n');
  const page = readFileSync(join(here, 'template.html'), 'utf8')
    .replaceAll('{{title}}', () => title)
    .replace('{{nav}}', () => links)
    .replace('{{body}}', () => body);
  writeFileSync(join(here, '../index.html'), page);
  console.log(`Wrote index.html with ${diagrams} diagrams`);
} finally {
  rmSync(temp, { recursive: true, force: true });
}
