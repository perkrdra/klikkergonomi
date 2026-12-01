import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import vm from 'node:vm';
const read = path => readFileSync(new URL(`../${path}`, import.meta.url), 'utf8');
function pageCounter() {
  const counter = {textContent:'0'};
  const handlers = {};
  const document = {querySelector:()=>counter,addEventListener(type, fn){handlers[type]=fn;}};
  vm.runInNewContext(read('public/app.js'),{document});
  return {counter, handlers};
}
test('counts every mouse button press on the page', () => {
  const {counter, handlers}=pageCounter();
  handlers.mousedown({button:0});
  handlers.mousedown({button:2});
  assert.equal(counter.textContent,'2');
  assert.equal(handlers.mouseup,undefined);
});
test('ignores touch compatibility events', () => {
  const {counter, handlers}=pageCounter();
  handlers.mousedown({sourceCapabilities:{firesTouchEvents:true}});
  assert.equal(counter.textContent,'0');
});
test('Worker serves assets and handles HEAD, missing paths and unsupported methods',async()=>{
  let source=read('cloudflare/worker.mjs');
  for(const [name,file] of [['html','index.html'],['css','style.css'],['js','app.js']]) {
    source=source.replace(`import ${name} from './${file}';`,`const ${name} = ${JSON.stringify(read(`public/${file}`))};`);
  }
  const {default:worker}=await import(`data:text/javascript;base64,${Buffer.from(source).toString('base64')}`);
  for(const [path,type] of [['/','text/html'],['/style.css','text/css'],['/app.js','application/javascript']]){
    const response=worker.fetch(new Request(`https://example.com${path}`));assert.equal(response.status,200);assert.ok(response.headers.get('content-type').startsWith(type));assert.ok((await response.text()).length>100);
  }
  assert.equal(await worker.fetch(new Request('https://example.com/',{method:'HEAD'})).text(),'');
  assert.equal(worker.fetch(new Request('https://example.com/missing')).status,404);
  assert.equal(worker.fetch(new Request('https://example.com/',{method:'POST'})).status,405);
});

// GitHub Pages serves main:/ while editable assets remain in public/.
test('GitHub Pages entry matches the editable page and uses correct asset paths',()=>{
  const expected=read('public/index.html').replace('href="style.css"','href="public/style.css"').replace('src="app.js"','src="public/app.js"');
  assert.equal(read('index.html'),expected,'Run npm run build:pages after changing public/index.html');
});
