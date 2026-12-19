let port, seq=0;
const kind=navigator.userAgent.includes("Edg/")?"2":"1";
function connect(){
  if(port)return;
  port=chrome.runtime.connectNative("local.screentree.bridge");
  port.onDisconnect.addListener(()=>{void chrome.runtime.lastError;port=null;});
}
async function update(){
  const generation=++seq;
  let domain="";
  try{
    const w=await chrome.windows.getLastFocused();
    if(w.focused&&!w.incognito){
      const [t]=await chrome.tabs.query({active:true,windowId:w.id});
      if(t&&!t.incognito&&/^https?:/.test(t.url||""))domain=new URL(t.url).hostname;
    }
  }catch{}
  if(generation!==seq)return;
  if(!domain&&!port)return;
  try{
    connect();
    port.postMessage(kind+(/^[a-z0-9.-]{1,253}$/.test(domain)?domain:""));
  }catch{port=null;}
}
chrome.windows.onFocusChanged.addListener(update);
chrome.tabs.onActivated.addListener(update);
chrome.tabs.onUpdated.addListener((_,info,tab)=>{if(tab.active&&info.url)update();});
chrome.runtime.onStartup.addListener(update);
chrome.runtime.onInstalled.addListener(update);
setInterval(()=>{if(port)update()},20000);
update();
