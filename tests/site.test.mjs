import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import vm from 'node:vm';
const read = path => readFileSync(new URL(`../${path}`, import.meta.url), 'utf8');
function pageCounter() {
  const counter = {textContent:'0'};
  const scroll = {textContent:'0 cm'};
  const move = {textContent:'0 cm'};
  const handlers = {};
  const windowHandlers = {};
  const found = {'#page-clicks':counter,'#page-scroll':scroll,'#page-move':move};
  const document = {querySelector:sel=>found[sel]??null,querySelectorAll:()=>[],addEventListener(type, fn){handlers[type]=fn;}};
  const window = {scrollY:0,addEventListener(type, fn){windowHandlers[type]=fn;}};
  vm.runInNewContext(read('public/app.js'),{document,window});
  return {counter, scroll, move, handlers, windowHandlers, window};
}
test('counts every mouse button press on the page', () => {
  const {counter, handlers}=pageCounter();
  handlers.mousedown({button:0});
  handlers.mousedown({button:2});
  assert.equal(counter.textContent,'2');
  assert.equal(handlers.mouseup,undefined);
});
test('adds up scroll distance in both directions and shows it in cm or m', () => {
  const {scroll, windowHandlers, window}=pageCounter();
  window.scrollY=960; windowHandlers.scroll();
  assert.equal(scroll.textContent,'25 cm');
  window.scrollY=0; windowHandlers.scroll();
  assert.equal(scroll.textContent,'51 cm');
  window.scrollY=3000; windowHandlers.scroll();
  assert.equal(scroll.textContent,'1,3 m');
});
test('adds up mouse movement and skips the jump after the pointer leaves the page', () => {
  const {move, handlers}=pageCounter();
  handlers.mousemove({clientX:0,clientY:0});
  handlers.mousemove({clientX:3000,clientY:4000});
  assert.equal(move.textContent,'1,3 m');
  handlers.mouseleave();
  handlers.mousemove({clientX:0,clientY:0});
  assert.equal(move.textContent,'1,3 m');
  handlers.mousemove({sourceCapabilities:{firesTouchEvents:true},clientX:900,clientY:0});
  assert.equal(move.textContent,'1,3 m');
});
test('ignores touch compatibility events', () => {
  const {counter, handlers}=pageCounter();
  handlers.mousedown({sourceCapabilities:{firesTouchEvents:true}});
  assert.equal(counter.textContent,'0');
});
test('Worker serves assets and handles HEAD, missing paths and unsupported methods',async()=>{
  let source=read('cloudflare/worker.mjs');
  for(const [name,file] of [['html','index.html'],['css','style.css'],['js','app.js'],['icon','favicon.svg']]) {
    source=source.replace(`import ${name} from './${file}';`,`const ${name} = ${JSON.stringify(read(`public/${file}`))};`);
  }
  for(const name of ['fraunces','frauncesItalic','figtree']) {
    source=source.replace(new RegExp(`import ${name} from '[^']+';`),`const ${name} = new Uint8Array(200).buffer;`);
  }
  assert.ok(!/^import /m.test(source),'every asset import must be stubbed');
  const {default:worker}=await import(`data:text/javascript;base64,${Buffer.from(source).toString('base64')}`);
  for(const [path,type] of [['/','text/html'],['/style.css','text/css'],['/app.js','application/javascript'],['/favicon.svg','image/svg+xml']]){
    const response=worker.fetch(new Request(`https://example.com${path}`));assert.equal(response.status,200);assert.ok(response.headers.get('content-type').startsWith(type));assert.ok((await response.text()).length>100);
  }
  for(const name of ['fraunces','fraunces-italic','figtree']){
    const response=worker.fetch(new Request(`https://example.com/fonts/${name}.woff2`));assert.equal(response.status,200);assert.equal(response.headers.get('content-type'),'font/woff2');assert.equal((await response.arrayBuffer()).byteLength,200);
    assert.ok(read('public/style.css').includes(`url(fonts/${name}.woff2)`));
  }
  assert.equal(await worker.fetch(new Request('https://example.com/',{method:'HEAD'})).text(),'');
  assert.equal(worker.fetch(new Request('https://example.com/missing')).status,404);
  assert.equal(worker.fetch(new Request('https://example.com/',{method:'POST'})).status,405);
});

// GitHub Pages serves main:/ while editable assets remain in public/.
test('GitHub Pages entry matches the editable page and uses correct asset paths',()=>{
  const expected=read('public/index.html').replace('href="style.css','href="public/style.css').replace('src="app.js','src="public/app.js').replace('href="favicon.svg','href="public/favicon.svg').replace('href="apple-touch-icon.png','href="public/apple-touch-icon.png').replaceAll('href="fonts/','href="public/fonts/');
  assert.equal(read('index.html'),expected,'Run npm run build:pages after changing public/index.html');
});
