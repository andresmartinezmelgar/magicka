import test from 'node:test';
import assert from 'node:assert/strict';

test('la aplicación conecta, filtra, exporta, importa y vuelve al servidor con el nuevo modelo',async()=>{
  const names=['document','window','location','history','sessionStorage','fetch','setTimeout','clearTimeout','setInterval','clearInterval'];
  const originals=new Map(names.map(name=>[name,Object.getOwnPropertyDescriptor(globalThis,name)]));
  const createUrl=URL.createObjectURL,revokeUrl=URL.revokeObjectURL;
  const nodes=new Map(),timers=new Map(),blobs=[],requests=[];
  let nextTimer=0;
  const element = id => {
    if(!nodes.has(id))nodes.set(id,{id,value:'',checked:false,disabled:false,hidden:false,open:false,
      textContent:'',innerHTML:'',classList:{toggle(){}},dataset:{},addEventListener(){},setAttribute(){},
      showModal(){this.open=true;},close(){this.open=false;},click(){},focus(){},setSelectionRange(){}});
    return nodes.get(id);
  };
  const day=new Date().toISOString().slice(0,10);
  const report = id => ({schemaVersion:1,runId:id.repeat(32),revision:600,gameVersion:'0.29.73',
    day,mode:'defense',map:'bastion',network:true,status:'completed',seconds:10,humans:1,bots:1,
    difficulty:2,winnerTeam:0,scores:[2,0],metrics:[
      {group:'humanElement',key:7,measure:'damage',value:10},
      {group:'botElement',key:7,measure:'damage',value:20}
    ]});
  const page={schemaVersion:1,start:day,end:day,reports:[report('a')],telemetry:[]};
  const listeners=new Map();
  let responseStatus = 200, networkFailure = false;
  const document={hidden:false,documentElement:{},querySelector(selector){
    return selector==='dialog[open]'?null:element(selector.slice(1));
  },querySelectorAll(){return [];},createElement(){return element('download');},
  addEventListener(name,callback){listeners.set(name,callback);},removeEventListener(name){listeners.delete(name);}};
  const fetch=async(url,options={})=>{
    requests.push({url,options});
    if(url==='./version.json')return {ok:true,json:async()=>({version:'0.29.81',commit:'fixture'})};
    if(!['https://arena.example.test/api/dashboard/history','https://arena.example.test/api/dashboard/live'].includes(url))
      throw Error('Petición no prevista: '+url);
    if (networkFailure) throw new TypeError('Network unavailable');
    if (responseStatus !== 200) return {ok:false,status:responseStatus};
    const value=url.endsWith('/history')?page:{...page,reports:[]};
    return {ok:true,status:200,headers:{get(){return 'fixture-etag';}},text:async()=>JSON.stringify(value)};
  };
  const settle=async()=>{for(let index=0;index<6;index++)await new Promise(resolve=>setImmediate(resolve));};
  try {
    Object.assign(globalThis,{document,fetch,location:{hash:'',hostname:'arena.example.test',protocol:'https:',origin:'https://arena.example.test'},
      window:{addEventListener(){},scrollTo(){}},history:{replaceState(){}},sessionStorage:{getItem(){return null;},setItem(){}},
      setTimeout(callback,delay){const id=++nextTimer;timers.set(id,{callback,delay});return id;},
      clearTimeout(id){timers.delete(id);},setInterval(){return ++nextTimer;},clearInterval(){}});
    URL.createObjectURL=blob=>{blobs.push(blob);return 'blob:fixture';};URL.revokeObjectURL=()=>{};
    await import('../web/app.mjs');
    await settle();
    assert.match(element('source-status').innerHTML,/Servidor conectado/);
    assert.equal(element('build-label').textContent,'Versión web: 0.29.81');
    assert.match(element('coverage').textContent,/1 documentos/);
    assert.ok(element('content').innerHTML.includes('a'.repeat(32)));
    assert.match(element('content').innerHTML,/Ver detalle/);
    // Use the real delegated click handler, not a direct renderer invocation.
    const go=(id)=>listeners.get('click')({target:{closest(selector){return selector==='[data-run]'?{dataset:{run:id}}:null;}}});
    const tab=(name)=>listeners.get('click')({target:{closest(selector){return selector==='[data-detail-tab]'?{dataset:{detailTab:name}}:null;}}});
    go('a'.repeat(32));assert.equal(element('detail').open,true);
    assert.match(element('detail-body').innerHTML,/Daño efectivo<\/span><span class="metric-info" aria-hidden="true">i<\/span><\/summary><p>[^<]*<\/p><\/details><b>30<\/b>/);
    assert.match(element('detail-body').innerHTML,/id="match-tab-content"[^>]+tabindex="0" role="region" aria-label="Resumen"/);
    element('match-tab-content').scrollTop=99;
    tab('combat');assert.match(element('detail-body').innerHTML,/Daño por elemento/);
    assert.equal(element('match-tab-content').scrollTop,0);
    assert.match(element('detail-body').innerHTML,/role="region" aria-label="Combate"/);
    assert.match(element('detail-body').innerHTML,/data-detail-tab="combat" aria-controls="match-tab-content" aria-pressed="true"/);
    element('detail').close();
    listeners.get('keydown')({key:'Enter',target:{dataset:{run:'a'.repeat(32)},matches:s=>s==='[data-run]'},preventDefault(){}});
    assert.equal(element('detail').open,true);assert.match(element('detail-body').innerHTML,/Daño efectivo/);
    element('detail').close();

    assert.ok(requests.filter(request=>request.url.includes('/api/dashboard/')).every(request=>request.options.credentials==='omit'));

    const bots=element('include-bots');bots.checked=false;bots.onchange({target:bots});
    go('a'.repeat(32));assert.match(element('detail-body').innerHTML,/Daño efectivo<\/span><span class="metric-info" aria-hidden="true">i<\/span><\/summary><p>[^<]*<\/p><\/details><b>10<\/b>/);element('detail').close();
    element('export').onclick();
    let csv=await blobs.at(-1).text();
    assert.equal(csv.split('\r\n')[1].split(';')[8],'"10"');

    const input=element('import');
    input.files=[{size:100,text:async()=>JSON.stringify([report('b')])}];
    await input.onchange({target:input});
    assert.match(element('source-status').innerHTML,/Archivo importado/);
    go('b'.repeat(32));assert.match(element('detail-body').innerHTML,new RegExp('b'.repeat(32)));assert.doesNotMatch(element('detail-body').innerHTML,new RegExp('a'.repeat(32)));element('detail').close();
    element('export').onclick();csv=await blobs.at(-1).text();
    assert.ok(csv.includes('b'.repeat(32))&&!csv.includes('a'.repeat(32)));

    input.files=[{size:2,text:async()=>'[]'}];await input.onchange({target:input});
    assert.match(element('settings-error').textContent,/No hay informes válidos/);
    element('export').onclick();assert.ok((await blobs.at(-1).text()).includes('b'.repeat(32)));

    element('server-data').onclick();await settle();
    assert.match(element('source-status').innerHTML,/Servidor conectado/);
    assert.equal(element('build-label').textContent,'Versión web: 0.29.81');
    element('export').onclick();csv=await blobs.at(-1).text();
    assert.ok(csv.includes('a'.repeat(32))&&!csv.includes('b'.repeat(32)));

    input.files=[{size:100,text:async()=>JSON.stringify([report('b')])}];
    await input.onchange({target:input});
    responseStatus = 503;
    element('server-data').onclick(); await settle();
    assert.match(element('source-status').innerHTML,/Servidor sin datos disponibles/);
    assert.match(element('content').innerHTML,/El servidor responde/);

    networkFailure = true;
    const poll = [...timers].find(([, timer]) => timer.delay === 15000);
    assert.ok(poll); timers.delete(poll[0]); poll[1].callback(); await settle();
    assert.match(element('source-status').innerHTML,/Sin conexión/);
  } finally {
    const source=await import('../web/public-data.mjs');source.stop();
    URL.createObjectURL=createUrl;URL.revokeObjectURL=revokeUrl;
    for(const [name,descriptor] of originals){if(descriptor)Object.defineProperty(globalThis,name,descriptor);else delete globalThis[name];}
  }
});
