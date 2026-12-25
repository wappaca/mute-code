const pp=require('/home/claude/hf/node_modules/puppeteer-core');const fs=require('fs');
(async()=>{const b=await pp.launch({executablePath:'/usr/bin/google-chrome',args:['--no-sandbox','--allow-file-access-from-files']});const p=await b.newPage();
for(let i=2;i<process.argv.length;i+=4){const[f,o,w,h]=process.argv.slice(i,i+4);await p.setViewport({width:+w,height:+h});await p.goto('file://'+f);await p.evaluate(()=>document.fonts.ready);await p.screenshot({path:o,omitBackground:o.endsWith('.png'),...(o.endsWith('.jpg')?{type:'jpeg',quality:93}:{})})}
await b.close()})();
