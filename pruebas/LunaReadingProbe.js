const fs=require('fs'),vm=require('vm'),assert=require('assert'),path=require('path');
const base=path.join(__dirname,'../integrations/luna');
const script=file=>fs.readFileSync(path.join(base,file),'utf8').match(/<script>([\s\S]*?)<\/script>/)[1];
function controller(storage){
 const ids={};for(const id of ['controls','brightness','contrast','saturation','brightness-value','contrast-value','saturation-value','status','original','soft','night'])ids[id]={value:'100',open:false,listeners:{},addEventListener(name,fn){this.listeners[name]=fn;}};
 const messages=[],parent={postMessage(message){messages.push(JSON.parse(JSON.stringify(message)));}};
 const context={document:{getElementById:id=>ids[id]},parent,localStorage:{getItem:key=>storage[key]||null,setItem:(key,value)=>storage[key]=value},window:{addEventListener(){}}};
 vm.runInNewContext(script('reading-controls.html'),context);
 return {ids,messages};
}
const storage={};let c=controller(storage);
assert.deepStrictEqual(c.messages.at(-1).values,{brightness:100,contrast:100,saturation:100});
c.ids.night.listeners.click();assert.deepStrictEqual(JSON.parse(storage['vn-reading-v1']),{brightness:60,contrast:100,saturation:85});
c=controller(storage);assert.strictEqual(c.messages.at(-1).values.brightness,60);
c.ids.brightness.value='-20';c.ids.brightness.listeners.input();assert.strictEqual(c.messages.at(-1).values.brightness,35);
c.ids.contrast.value='999';c.ids.contrast.listeners.input();assert.strictEqual(c.messages.at(-1).values.contrast,125);
c.ids.original.listeners.click();assert.deepStrictEqual(c.messages.at(-1).values,{brightness:100,contrast:100,saturation:100});
c.ids.controls.open=true;c.ids.controls.listeners.toggle();assert(c.messages.at(-1).open);
const elements={},listeners={};
function element(){return {style:{},contentWindow:{postMessage(){}},addEventListener(){}};}
const context={window:{innerHeight:160,addEventListener:(name,fn)=>listeners[name]=fn},document:{getElementById:id=>elements[id]||null,createElement:element,head:{appendChild:e=>elements[e.id]=e},body:{appendChild:e=>elements[e.id]=e}}};
vm.runInNewContext(script('extra-reading.html'),context);
const frame=elements['vn-reading-frame'],style=elements['vn-manual-reading-style'];
listeners.message({source:{},data:{type:'vn-reading-v1',values:{brightness:35}}});assert(!style.textContent);
listeners.message({source:frame.contentWindow,data:{type:'vn-reading-v1',values:{brightness:60,contrast:100,saturation:85},open:true}});
assert.match(style.textContent,/brightness\(0.6\) contrast\(1\) saturate\(0.85\)/);
assert(!/opacity|font-size|text-shadow/.test(style.textContent));assert.strictEqual(frame.style.width,'320px');
console.log('PASS: valores, límites, presets, guardado y restauración; mensajes de origen comprobado; filtro sin alterar opacidad ni geometría del texto.');
