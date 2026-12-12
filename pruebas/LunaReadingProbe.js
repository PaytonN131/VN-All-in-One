const fs=require('fs'),vm=require('vm'),assert=require('assert'),path=require('path');
const base=path.join(__dirname,'../integrations/luna');
const script=file=>fs.readFileSync(path.join(base,file),'utf8').match(/<script>([\s\S]*?)<\/script>/)[1];
function provider(storage){
 const messages=[],scripts=[],timers=[];
 const parent={postMessage:message=>messages.push(JSON.parse(JSON.stringify(message)))};
 const window={addEventListener(){}};
 const context={Date,parent,window,setTimeout:(fn,ms)=>timers.push({fn,ms}),localStorage:{getItem:key=>storage[key]||null,setItem:(key,value)=>storage[key]=value},document:{createElement:()=>({remove(){this.removed=true;}}),head:{appendChild:e=>scripts.push(e)}}};
 vm.runInNewContext(script('reading-controls.html'),context);return {window,messages,scripts,timers};
}
const storage={};let p=provider(storage);
assert.deepStrictEqual(p.messages.at(-1).values,{brightness:100,contrast:100,saturation:100});
p.window.VNReadingApplySettings({brightness:60,contrast:100,saturation:85});
assert.deepStrictEqual(JSON.parse(storage['vn-reading-v1']),{brightness:60,contrast:100,saturation:85});
p=provider(storage);assert.strictEqual(p.messages.at(-1).values.brightness,60);
p.window.VNReadingApplySettings({brightness:-20,contrast:999,saturation:100});assert.strictEqual(p.messages.at(-1).values.brightness,35);assert.strictEqual(p.messages.at(-1).values.contrast,125);
let count=p.messages.length;p.window.VNReadingApplySettings(null);assert.strictEqual(p.messages.length,count);
p.scripts[0].onload();assert(p.scripts[0].removed);assert.strictEqual(p.timers[0].ms,250);
const elements={},listeners={};
function element(){return {style:{},attributes:{},contentWindow:{postMessage(){}},setAttribute(k,v){this.attributes[k]=v;},addEventListener(){}};}
const context={window:{addEventListener:(name,fn)=>listeners[name]=fn},document:{getElementById:id=>elements[id]||null,createElement:element,head:{appendChild:e=>elements[e.id]=e},body:{appendChild:e=>elements[e.id]=e}}};
vm.runInNewContext(script('extra-reading.html').replace('__VN_READING_BACKGROUND__',JSON.stringify({color:'rgba(244,152,255,0.05)',radius:12})),context);
const frame=elements['vn-reading-frame'],style=elements['vn-manual-reading-style'];
assert.match(frame.style.cssText,/display:none/);assert.strictEqual(frame.attributes['aria-hidden'],'true');
listeners.message({source:{},data:{type:'vn-reading-v2',values:{brightness:35}}});assert(!style.textContent);
listeners.message({source:frame.contentWindow,data:{type:'vn-reading-v2',values:{brightness:60,contrast:100,saturation:85}}});
assert.match(style.textContent,/brightness\(0.6\) contrast\(1\) saturate\(0.85\)/);assert.match(style.textContent,/#vn-reading-background/);
assert(!/opacity|font-size|text-shadow/.test(style.textContent));assert.match(elements['vn-reading-background'].style.cssText,/rgba\(244,152,255,0.05\)/);
assert(!fs.readFileSync(path.join(base,'reading-controls.html'),'utf8').match(/<button|<details|<input|<summary/));
console.log('PASS: texto y fondo con el mismo brillo, alfa preservado, valores y persistencia; proveedor oculto sin botones; lectura local limitada y mensajes de origen comprobado.');
