import {readFile, writeFile} from 'node:fs/promises';
const root = new URL('../', import.meta.url);
const html = await readFile(new URL('public/index.html', root), 'utf8');
await writeFile(new URL('index.html', root), html.replace('href="style.css', 'href="public/style.css').replace('src="app.js', 'src="public/app.js').replace('href="favicon.svg', 'href="public/favicon.svg').replace('href="apple-touch-icon.png', 'href="public/apple-touch-icon.png').replaceAll('href="fonts/', 'href="public/fonts/'));
