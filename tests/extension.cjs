const fs=require("node:fs"),vm=require("node:vm"),assert=require("node:assert/strict"),crypto=require("node:crypto");
const manifest=require("../extension/manifest.json");
const id=crypto.createHash("sha256").update(Buffer.from(manifest.key,"base64")).digest("hex").slice(0,32).replace(/./g,x=>String.fromCharCode(parseInt(x,16)+97));
assert.ok(fs.readFileSync(__dirname+"/../ui/Data.cs","utf8").includes("chrome-extension://"+id+"/"));
assert.equal(manifest.incognito,"not_allowed");
const script=fs.readFileSync(__dirname+"/../extension/worker.js","utf8");
async function run(edge){
 const output=[],event={addListener(){}};
 const tab={url:"https://example.com/account/private?token=example#page",incognito:false};
 const w={focused:true,id:5};
 const runtime={onInstalled:event,onStartup:event,connectNative(name){
    assert.equal(name,"local.screentree.bridge");
    return {postMessage(value){output.push(value)},onDisconnect:event};
 }};
 const chrome={runtime,windows:{onFocusChanged:event,async getLastFocused(){return w}},
    tabs:{onActivated:event,onUpdated:event,async query(){return [tab]}}};
 const context=vm.createContext({chrome,navigator:{userAgent:edge?"Edg/150":"Chrome/150"},URL,setInterval(){}});
 await vm.runInContext(script,context);
 const prefix=edge?"2":"1";
 assert.equal(output.at(-1),prefix+"example.com");
 for(const url of ["chrome://settings","file:///c:/a.txt","edge://about","about:blank"]){
    tab.url=url;await context.update();assert.equal(output.at(-1),prefix);
 }
 tab.url="https://example.com/";tab.incognito=true;await context.update();assert.equal(output.at(-1),prefix);
 tab.incognito=false;w.focused=false;await context.update();assert.equal(output.at(-1),prefix);
}
Promise.all([run(false),run(true)]).then(()=>console.log("PASS: browser ID, domain only, private tabs, internal pages, focus loss (mock Chrome & Edge APIs)"));
