// Builds ../index.html from the README files. Diagrams are embedded as SVG, so the page works offline.
import { execFile } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, posix } from 'node:path';
import { fileURLToPath } from 'node:url';
import { promisify } from 'node:util';
import { Marked } from 'marked';

// To add a document, add a tab here. A tab whose first file does not exist is left out.
const tabs = [
  { id: 'overview', name: 'Overview', files: ['README.md', 'design/README.md'] },
  { id: 'application', name: 'Application', files: ['design/application/README.md'] },
  { id: 'database', name: 'Database', files: ['design/database/README.md'] },
  { id: 'backend', name: 'Backend', files: ['backend/README.md'] },
  { id: 'frontend', name: 'Frontend', files: ['frontend/README.md'] },
];

const here = dirname(fileURLToPath(import.meta.url));
const root = join(here, '../..');
const chrome = '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const env = { ...process.env };
if (!env.PUPPETEER_EXECUTABLE_PATH && existsSync(chrome)) env.PUPPETEER_EXECUTABLE_PATH = chrome;

const escape = (text) => text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/"/g, '&quot;');
const plain = (html) => html.replace(/<[^>]+>/g, '');
const present = tabs.filter((tab) => existsSync(join(root, tab.files[0])));
const tabOf = (path) => present.find((tab) => tab.files.includes(path) || tab.files.includes(`${path}/README.md`));
const diagrams = [];

/** Points links between README files at their tabs, and other files at their place in the repository. */
function resolveLink(href, tab, file) {
  if (/^[a-z]+:/i.test(href)) return href;
  if (href.startsWith('#')) return `#${tab.id}/${href.slice(1)}`;
  const [target, anchor] = href.split('#');
  const path = posix.join(posix.dirname(file), target).replace(/\/$/, '');
  const linked = tabOf(path);
  if (linked) return `#${linked.id}${anchor ? `/${anchor}` : ''}`;
  if (!existsSync(join(root, path))) console.warn(`Warning: ${file} links to ${path}, which does not exist`);
  return posix.relative('design', path);
}

function renderTab(tab) {
  const nav = [];
  const used = new Map();
  let heading = tab.name;

  // Same anchors as GitHub, prefixed with the tab, so links in the Markdown work in both places.
  function anchor(html) {
    const base = plain(html).toLowerCase().replace(/[^\w\- ]/g, '').replace(/ /g, '-');
    const count = used.get(base) ?? 0;
    used.set(base, count + 1);
    return `${tab.id}/${base}${count ? `-${count}` : ''}`;
  }

  const html = tab.files.filter((file) => existsSync(join(root, file))).map((file, fileIndex) => {
    const marked = new Marked({
      renderer: {
        heading({ tokens, depth }) {
          const text = this.parser.parseInline(tokens);
          const id = anchor(text);
          const level = fileIndex ? depth + 1 : depth; // one h1 per tab
          heading = plain(text);
          if (level === 2 || level === 3) nav.push(`<a class="d${level}" href="#${id}">${text}</a>`);
          return `<h${level} id="${id}">${text}</h${level}>\n`;
        },
        link({ href, tokens }) {
          const target = resolveLink(href, tab, file);
          return `<a href="${escape(target)}">${this.parser.parseInline(tokens)}</a>`;
        },
        code({ text, lang }) {
          if (lang !== 'mermaid') return `<div class="code"><pre tabindex="0"><code>${escape(text)}</code></pre></div>\n`;
          diagrams.push(text);
          return `<figure role="group" aria-label="Diagram: ${heading}">{{diagram-${diagrams.length}}}</figure>\n`;
        },
      },
      hooks: {
        postprocess: (output) => output
          .replaceAll('<table>', '<div class="table" tabindex="0"><table>')
          .replaceAll('</table>', '</table></div>'),
      },
    });
    // The sidebar replaces the Markdown's own contents list.
    const markdown = readFileSync(join(root, file), 'utf8').replace(/## Contents\n[\s\S]*?(?=\n## )/, '');
    return marked.parse(markdown);
  }).join('\n');

  return `<section id="${tab.id}" class="tab" aria-label="${tab.name}">
<nav class="side" aria-label="${tab.name} contents">\n${nav.join('\n')}\n</nav>
<div class="doc">\n${html}</div>
</section>`;
}

async function renderDiagrams(page) {
  const temp = mkdtempSync(join(tmpdir(), 'design-html-'));
  try {
    const svgs = await Promise.all(diagrams.map(async (source, index) => {
      const id = `diagram-${index + 1}`;
      const input = join(temp, `${id}.mmd`);
      const output = join(temp, `${id}.svg`);
      writeFileSync(input, source);
      await promisify(execFile)(join(here, 'node_modules/.bin/mmdc'),
        ['-i', input, '-o', output, '-I', id, '-b', 'white', '-q'], { env });
      return readFileSync(output, 'utf8').replace(/<\?xml.*?\?>/, '');
    }));
    return page.replace(/\{\{diagram-(\d+)\}\}/g, (_, number) => svgs[number - 1]);
  } finally {
    rmSync(temp, { recursive: true, force: true });
  }
}

const body = present.map(renderTab).join('\n');
const page = readFileSync(join(here, 'template.html'), 'utf8')
  .replace('{{tabs}}', () => present.map((tab) => `<a href="#${tab.id}">${tab.name}</a>`).join('\n'))
  .replace('{{body}}', () => body);
writeFileSync(join(here, '../index.html'), await renderDiagrams(page));
console.log(`Wrote design/index.html: ${present.map((tab) => tab.name).join(', ')}; ${diagrams.length} diagrams`);
