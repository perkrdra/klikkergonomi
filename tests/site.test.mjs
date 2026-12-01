import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import vm from 'node:vm';
const read = path => readFileSync(new URL(`../${path}`, import.meta.url), 'utf8');
function demo() {
  const node = () => ({style:{}, handlers:{}, children:[], textContent:'',
    addEventListener(type, fn){this.handlers[type]=fn;},
    append(...children){this.children.push(...children);},
    replaceChildren(...children){this.children=children;},
    getBoundingClientRect(){return {left:0,top:0};}
  });
  const nodes = new Map();
  const get = selector => {if(!nodes.has(selector)) nodes.set(selector,node());return nodes.get(selector);};
  const document = {querySelector:get,querySelectorAll:()=>[],createElement:node,addEventListener(){}};
  vm.runInNewContext(read('public/app.js'),{document,Math});
  return get;
}
test('counts button chords, ignores releases and stops on pause', () => {
  const get=demo(); get('#toggle').handlers.click();
  const pad=get('#pad');
  pad.handlers.mousedown({button:0,buttons:1});
  pad.handlers.mousedown({button:2,buttons:3});
  assert.equal(get('#clicks').textContent,'2');
  assert.equal(pad.handlers.mouseup,undefined);
  get('#toggle').handlers.click(); pad.handlers.mousedown({button:0});
  assert.equal(get('#clicks').textContent,'2');
});
test('ignores touch compatibility events and resets totals',()=>{
  const get=demo();get('#toggle').handlers.click();
  get('#pad').handlers.mousedown({sourceCapabilities:{firesTouchEvents:true}});
  assert.equal(get('#clicks').textContent,'');
  get('#pad').handlers.pointermove({pointerType:'mouse',clientX:0,clientY:0});
  get('#pad').handlers.pointermove({pointerType:'mouse',clientX:3,clientY:4});
  assert.equal(get('#distance').textContent,'5');
  get('#pad').handlers.pointerleave();
  get('#pad').handlers.pointermove({pointerType:'mouse',clientX:300,clientY:400});
  assert.equal(get('#distance').textContent,'5');
  get('#reset').handlers.click();assert.equal(get('#distance').textContent,'0');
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
