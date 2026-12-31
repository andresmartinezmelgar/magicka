/** Prueba geométrica real del Observatorio en Chromium, sin conectarse a producción. */
import assert from 'node:assert/strict';
import {readFile,mkdir} from 'node:fs/promises';
import {createRequire} from 'node:module';
import {resolve,dirname,extname} from 'node:path';
import {fileURLToPath} from 'node:url';

const require=createRequire(import.meta.url);
const {chromium}=require(process.env.ARCANA_PLAYWRIGHT_MODULE||'playwright');
const web=resolve(dirname(fileURLToPath(import.meta.url)),'../web');
const images=process.env.ARCANA_BROWSER_CAPTURES;
if(images)await mkdir(images,{recursive:true});
const origin='https://arena.example.test';
const day=new Date().toISOString().slice(0,10);
const version=JSON.parse(await readFile(resolve(web,'version.json'),'utf8')).version;
const report={schemaVersion:1,runId:'a'.repeat(32),revision:7200,gameVersion:version,day,mode:'defense',map:'bastion',network:true,status:'completed',seconds:120,humans:1,bots:3,difficulty:8,winnerTeam:-1,scores:[0,0],metrics:[
 {group:'humanElement',key:7,measure:'damage',value:100000000},
 {group:'botElement',key:7,measure:'damage',value:25000000}
]};
const mime={'.html':'text/html;charset=utf-8','.css':'text/css;charset=utf-8','.mjs':'text/javascript;charset=utf-8','.json':'application/json','.svg':'image/svg+xml'};
const browser=await chromium.launch({headless:true,...(process.env.ARCANA_CHROME?{executablePath:process.env.ARCANA_CHROME}:{})});
try{
 for(const [width,height] of [[320,568],[393,852],[600,900],[900,600],[1440,900]]){
   const mobile=width<=600;
   const page=await browser.newPage({viewport:{width,height},deviceScaleFactor:1,isMobile:mobile,hasTouch:mobile});
   await page.route('**/*',async route=>{
     const url=new URL(route.request().url());
     if(url.origin!==origin)return route.abort();
     if(url.pathname==='/api/dashboard/history'||url.pathname==='/api/dashboard/live'){
       return route.fulfill({json:{schemaVersion:1,start:day,end:day,reports:url.pathname.endsWith('/history')?[report]:[],telemetry:[]}});
     }
     const name=url.pathname==='/'?'index.html':url.pathname.slice(1);
     if(!/^[a-zA-Z0-9._-]+$/.test(name))return route.abort();
     try{return await route.fulfill({body:await readFile(resolve(web,name)),contentType:mime[extname(name)]||'application/octet-stream'});}
     catch{return route.fulfill({status:404,body:'Not found'});}
   });
   await page.goto(origin+'/');
   await page.locator('#source-status').filter({hasText:'Servidor conectado'}).waitFor();
   await page.locator('[data-run]').first().waitFor();
   await page.locator('#build-label').filter({hasText:version}).waitFor();
   const checkWidth=async label=>{
     const layout=await page.evaluate(()=>({document:document.documentElement.clientWidth,scroll:document.documentElement.scrollWidth,workspace:document.querySelector('.workspace').getBoundingClientRect().width,scale:visualViewport.scale}));
     assert.ok(layout.scroll<=layout.document+2,`${width} ${label}: scroll horizontal ${JSON.stringify(layout)}`);
     if(mobile){
       assert.ok(layout.workspace>=width-2,`${width} ${label}: contenido encogido ${JSON.stringify(layout)}`);
       assert.ok(Math.abs(layout.scale-1)<0.02,`${width}: el navegador reduce la escala ${layout.scale}`);
     }
   };
   const checkButtonText=async (label,root='body')=>{
     const failures=await page.locator(root).evaluate(root=>{
       const errors=[];
       for(const button of root.querySelectorAll('button')){
         const box=button.getBoundingClientRect();
         if(!box.width||!box.height||getComputedStyle(button).visibility==='hidden')continue;
         const walker=document.createTreeWalker(button,NodeFilter.SHOW_TEXT);
         while(walker.nextNode()){
           const node=walker.currentNode,text=node.textContent.trim();
           if(!text)continue;
           const style=getComputedStyle(node.parentElement);
           if(parseFloat(style.fontSize)<10)errors.push({text,reason:'texto oculto o ilegible'});
           const range=document.createRange();range.selectNodeContents(node);
           for(const r of range.getClientRects()){
             if(r.width&&r.height&&(r.left<box.left-1||r.right>box.right+1||r.top<box.top-1||r.bottom>box.bottom+1))
               errors.push({text,reason:'fuera del botón',button:box.toJSON(),textRect:r.toJSON()});
           }
         }
       }
       return errors;
     });
     assert.deepEqual(failures,[],`${width} ${label}: texto fuera del botón`);
   };
   await checkWidth('resumen');
   await checkButtonText('resumen');
   assert.ok(await page.locator('#export .button-label').isVisible(),'Exportar debe conservar su texto también en móvil');
   // Simular una etiqueta traducida/larga con un ancho deliberadamente estrecho.
   await page.locator('#export').evaluate(button=>{
     button.style.width='110px';button.querySelector('.button-label').textContent='Exportar estadísticas completas';
   });
   await checkButtonText('etiqueta larga');
   await page.locator('#export').evaluate(button=>{
     button.style.removeProperty('width');button.querySelector('.button-label').textContent='Exportar CSV';
   });
   const verifyNotes=async selector=>{
     const notes=await page.locator(selector).all();
     for(const note of notes){
       if(!await note.isVisible())continue;
       const header=note.locator('summary'),title=header.locator('.metric-title'),info=header.locator('.metric-info');
       const geometry=async()=>note.evaluate(el=>{
         const rect=selector=>{const r=el.querySelector(selector).getBoundingClientRect();return [r.x,r.y,r.width,r.height]};
         return {header:rect('summary'),title:rect('.metric-title'),info:rect('.metric-info')};
       });
       await header.scrollIntoViewIfNeeded();
       const before=await geometry();
       await header.click();
       assert.ok(await note.evaluate(el=>el.open),'Comentario inaccesible');
       assert.ok(await note.locator('p').isVisible(),'Comentario no visible');
       const after=await geometry();
       for(const key of ['header','title','info']){
         // Comparar geometría horizontal y altura. El scroll puede cambiar al expandir.
         for(const axis of [0,2,3])assert.ok(Math.abs(before[key][axis]-after[key][axis])<=1,
           `${width} ${selector} ${key}: la cabecera se mueve al abrir ${JSON.stringify({before,after})}`);
       }
       assert.ok(after.info[0]>=after.title[0]+after.title[2]-1,'El icono invade el título');
       assert.ok(await note.locator('p').evaluate(p=>p.getBoundingClientRect().top>=p.previousElementSibling.getBoundingClientRect().bottom-1),'El texto no queda debajo de la cabecera');
       await checkWidth('comentario abierto');
       await header.click();
       assert.ok(!(await note.locator('p').isVisible()),'Comentario permanente');
     }
   };
   await verifyNotes('#content .metric-note');
   assert.ok(await page.locator('#content table thead').count()>0,'Tabla sin cabecera semántica');
   if(images&&[393,1440].includes(width))await page.screenshot({path:resolve(images,`resumen-${width}.png`)});
   await page.locator('[data-run]').first().click();
   await page.locator('#detail[open]').waitFor();
   await checkWidth('detalle');
   await checkButtonText('detalle','#detail');
   await verifyNotes('#detail .metric-note');
   const modal=await page.locator('#detail').boundingBox();
   assert.ok(modal&&modal.width<=width+2&&modal.height<=height+2&&modal.x>=-1&&modal.y>=-1,`Modal fuera de pantalla (${width}): ${JSON.stringify(modal)}`);
   if(mobile)assert.ok(Math.abs(modal.width-width)<=2&&Math.abs(modal.height-height)<=2,`Modal móvil sin pantalla completa: ${JSON.stringify(modal)}`);
   for(const tab of await page.locator('[data-detail-tab]').all()){
     const box=await tab.boundingBox();
     assert.ok(box&&box.x>=modal.x-1&&box.x+box.width<=modal.x+modal.width+1&&box.height>=43,`Pestaña inaccesible en ${width}: ${JSON.stringify(box)}`);
   }
   await page.locator('[data-detail-tab="combat"]').click();
   await page.locator('#match-tab-content[aria-label="Combate"]').waitFor();
   if(images&&[393,1440].includes(width))await page.screenshot({path:resolve(images,`detalle-${width}.png`)});
   await page.locator('#detail button[aria-label="Cerrar"]').click();
   await page.locator('#detail[open]').waitFor({state:'hidden'});
   for(const view of ['matches','players','elements','connection','live']){
     await page.locator(`#navigation a[href="#${view}"]`).click();
     await page.waitForFunction(v=>location.hash==='#'+v,view);
     await checkWidth(view);
     await checkButtonText(view);
     await verifyNotes('#content .metric-note');
   }
   console.log(`RESPONSIVE_OK ${width}x${height}`);
   await page.close();
 }
}finally{await browser.close();}
