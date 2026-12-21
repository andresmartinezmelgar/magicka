import {ELEMENTS,COLORS,ATTACKS,CLASSES,MODES,MAPS,metric,matchPlayers,playersRanking,pingSummary,selectionUsage} from './model.mjs';
import {escapeHtml as esc,formatNumber as fmt} from './format.mjs';
import {selectionTime,selectionDetails,hasSelectionData,playerSelection} from './selection-view.mjs';
import {tag,metricNote} from './view-components.mjs';

const ENEMIES=['Minion','Arquero','Mago invasor','Comandante','Tanque','Coloso','Corredor','Bruto','Detonador','Chamán','Conjurador ígneo','Tejedor glacial','Guardián rúnico','Prisma elemental','Oráculo de asedio'];
const TIERS=['Plata','Oro','Platino','Diamante','Mítico'];
const SLOTS=['Botas','Gorro','Pecho','Arma','Anillo de oro','Anillo mágico'];
const FAMILIES=['Mixto','Vida','Escudo','Fuego','Agua','Frío','Rayo','Arcano','Tierra'];
const RELICS=['Potencia','Protección','Regeneración','Vitalidad','Agilidad','Energía','Sanación'];
const PRESETS={easy:'Fácil',normal:'Normal',hard:'Difícil',infernal:'Infernal'};
const SOURCES=['Directo','Área','Aura','Quemadura'];
const HEADER=['runId','day','mode','map','gameVersion','network'];
const totalMeasures=[['Daño a vida','damage'],['Daño a escudos','shieldDamage'],['Bajas','kills'],['Muertes','deaths'],['Lanzamientos','casts'],['Impactos','hits'],['Curación efectiva','healing'],['Escudo concedido','shieldGranted'],['Escudo reparado','shieldRepaired'],['Inmunidades','immuneHits'],['Exceso de daño','overkill'],['Fuego amigo','friendlyDamage'],['Daño propio','selfDamage'],['Reanimaciones','revives'],['Capturas','captures']];
const sum = (items,fn) => items.reduce((n,x)=>n+fn(x),0);
const detailSection=(title,body,note='')=>`<section class="match-section"><div class="metric-heading">${metricNote(title,note,'h3')}</div>${body}</section>`;
const missing=(message='Sin datos registrados en esta partida.')=>`<p class="match-empty">${message}</p>`;
const number=v=>fmt(v,1);
const stat=(label,value,description='')=>`<div class="detail-stat">${description?metricNote(label,description):`<span class="metric-title">${esc(label)}</span>`}<b>${value}</b></div>`;
const stats=items=>`<div class="detail-grid match-stats">${items.map(([l,v,d])=>stat(l,v,d)).join('')}</div>`;
const statRows=items=>items.length?`<dl class="match-values">${items.map(([l,v])=>`<div><dt>${l}</dt><dd>${v}</dd></div>`).join('')}</dl>`:missing();
const table=(label,headers,rows)=>rows.length?`<div class="table-scroll match-table"><table class="table" aria-label="${esc(label)}"><thead><tr>${headers.map((h,i)=>`<th scope="col"${i?' class="number"':''}>${h}</th>`).join('')}</tr></thead><tbody>${rows.map(row=>`<tr>${row.map((v,i)=>`<td${i?' class="number"':''}>${v}</td>`).join('')}</tr>`).join('')}</tbody></table></div>`:missing();
const has=(r,g,k,m)=>r.metrics.some(x=>x.group===g&&x.key===k&&x.measure===m);
const total=(r,m)=>has(r,'total',0,m)?metric(r,'total',0,m):null;
const keys=(r,groups)=>[...new Set(r.metrics.filter(m=>groups.includes(m.group)).map(m=>m.key))];
const read=(r,groups,key,measure)=>sum(groups,g=>metric(r,g,key,measure));
const groupsFor=(suffix,bots)=>['human'+suffix,...(bots?['bot'+suffix]:[])];
function combatGroups(report,suffix,bots,legacy){
  const scoped=groupsFor(suffix,bots);
  return !keys(report,groupsFor(suffix,true)).length&&keys(report,[legacy]).length
    ? {groups:[legacy],scope:'Todos los actores · informe sin separación de humanos y bots'}
    : {groups:scoped,scope:bots?'Humanos y bots':'Solo humanos'};
}
const playerActors=(r,bots)=>keys(r,['actor']).filter(k=>k<64&&(bots||k%32<16));
const damage=(r,g,k)=>read(r,g,k,'damage')+read(r,g,k,'shieldDamage');
const actorValue=(r,actors,m)=>actors.length?sum(actors,k=>metric(r,'actor',k,m)):null;
const recipeName=key=>{const parts=[];while(key>0){parts.unshift(ELEMENTS[key%9-1]);key=Math.floor(key/9);}return parts.join(' + ')||'Sin elementos';};

// Performance snapshots may precede the final revision. Never mix another run,
// incompatible header or a later revision, nor count several reports of a client.
export function matchStreams(report,streams){
  const latest=new Map();
  for(const s of streams){
    if(!HEADER.every(k=>s[k]===report[k])||s.revision>report.revision)continue;
    const old=latest.get(s.reporterId);
    if(!old||s.revision>old.revision||s.revision===old.revision&&s.updatedAt>old.updatedAt)latest.set(s.reporterId,s);
  }
  return [...latest.values()];
}
function closingSnapshot(report,streams){
  return streams.filter(s=>HEADER.every(k=>s[k]===report[k])&&s.revision===report.revision&&s.status===report.status&&s.players.length)
    .sort((a,b)=>b.updatedAt-a.updatedAt)[0];
}
function playerDamage(report,players,bots){
  const groups=groupsFor('Element',bots), actors=playerActors(report,bots);
  if(keys(report,groups).length)return sum([...ELEMENTS.keys()],k=>damage(report,groups,k));
  if(actors.length)return actorValue(report,actors,'damage')+actorValue(report,actors,'shieldDamage');
  if(report.participants?.length&&!report.participantsPartial&&players)return sum(players,p=>p.damage);
  return null;
}
function summary(report,bots,players){
  const actors=playerActors(report,bots), d=playerDamage(report,players,bots), scope=bots?'Humanos y bots':'Solo humanos';
  const complete=report.participants?.length&&!report.participantsPartial;
  const playerTotal=m=>complete&&players?sum(players,p=>p[m]):actorValue(report,actors,m);
  const result=report.status==='completed'&&report.winnerTeam>=0?`Equipo ${report.winnerTeam+1}`:'Sin ganador registrado';
  const cards=[['Daño efectivo',number(d),scope+' · vida + escudo'],['Duración',selectionTime(report.seconds)],['Humanos / bots',`${fmt(report.humans)} / ${fmt(report.bots)}`],['Bajas de jugadores',fmt(playerTotal('kills')),scope],['Muertes de jugadores',fmt(playerTotal('deaths')),scope]];
  if(report.mode==='defense')cards.push(['Dificultad alcanzada',fmt(report.difficulty),PRESETS[report.survivalPreset]||'']);
  else cards.push(['Resultado',result,`Marcador ${fmt(report.scores[0])} – ${fmt(report.scores[1])}`]);
  const support=[['Daño a vida',actorValue(report,actors,'damage')],['Daño a escudos',actorValue(report,actors,'shieldDamage')],['Daño recibido (vida)',actorValue(report,actors,'damageReceived')],['Daño absorbido',actorValue(report,actors,'shieldAbsorbed')],['Curación realizada',actorValue(report,actors,'healing')],['Curación recibida',actorValue(report,actors,'healingReceived')],['Escudo concedido',actorValue(report,actors,'shieldGranted')],['Escudo reparado',actorValue(report,actors,'shieldRepaired')],['Lanzamientos',actorValue(report,actors,'casts')],['Reanimaciones',actorValue(report,actors,'revives')]];
  const selection=selectionUsage(report);
  return stats(cards)+`<div class="match-columns">`+
    detailSection('Combate de jugadores ('+scope.toLowerCase()+')',statRows(support.filter(([,v])=>v!==null).map(([l,v])=>[l,number(v)])),scope+'. Los datos se agrupan por clase y equipo.')+
    detailSection('Totales de la partida',statRows(totalMeasures.filter(([,m])=>total(report,m)!==null).map(([l,m])=>[l,number(total(report,m))])),'Todos los actores, incluidos enemigos y entorno; no se suman a los totales de jugadores.')+`</div>`+
    (hasSelectionData(selection)?detailSection('Selección de elementos',selectionDetails(selection),'Tiempo acumulado de humanos con control del personaje.'): '')+
    (report.mode==='defense'&&report.tuning?detailSection('Ajustes de Supervivencia',stats([['Vida de enemigos',fmt(report.tuning.health)+' %'],['Daño de enemigos',fmt(report.tuning.damage)+' %']]),'Multiplicadores personalizados de la sala, adicionales a la dificultad.'): '');
}
function playersView(report,streams,bots,players){
  if(!players)return detailSection('Por jugador',missing('No se guardó un desglose individual para este cierre. Los totales de combate siguen disponibles.'));
  if(!players.length)return detailSection('Por jugador',missing('No hay participantes visibles con el filtro actual.'));
  const rows=players.map(p=>`<article class="match-player"><div class="match-player-head"><div><h4>${esc(p.name||'Participante')}</h4><small>${CLASSES[p.wizardType]} · Equipo ${p.team+1}${p.bot?' · Bot':''}</small></div><b>${number(p.damage)}<small>Daño efectivo</small></b></div>${statRows([['Daño a vida',number(p.healthDamage)],['Daño a escudo',number(p.shieldDamage)],['Bajas',fmt(p.kills)],['Muertes',fmt(p.deaths)],...(p.firstDeathSeconds!=null?[['Primera muerte',selectionTime(p.firstDeathSeconds)]]:[]),...(report.seconds>0?[['Daño / segundo de partida',number(p.damage/report.seconds)]]:[])])}${playerSelection(p)?`<p class="match-note">${playerSelection(p)}</p>`:''}${p.gear?.length?`<details class="match-gear"><summary>Equipamiento al cierre (${p.gear.length})</summary><ul>${[...p.gear].sort((a,b)=>a.slot-b.slot).map(g=>`<li><strong>${SLOTS[g.slot]}</strong><span>${TIERS[g.tier]} · ${FAMILIES[g.family]} · +${g.level}</span></li>`).join('')}</ul></details>`:''}</article>`);
  const snap=closingSnapshot(report,streams);
  const elemental=snap?playersRanking([snap],bots):[];
  const perElement=elemental.length?detailSection('Daño hostil por elemento y participante',table('Daño por elemento',['Participante',...ELEMENTS],elemental.map(p=>[esc(p.name||'Participante'),...ELEMENTS.map((_,k)=>number(p.health[k]+p.shield[k]))])),'Captura de telemetría del mismo cierre. Sus alias no se vinculan con los identificadores anónimos del histórico. Excluye fuego amigo y daño propio.') : '';
  return detailSection('Por jugador',`${report.participantsPartial?'<p class="match-caution">Desglose parcial: faltan participantes en origen.</p>':''}<div class="match-players-grid">${rows.join('')}</div>`,report.participants?.length?'Registro anónimo al finalizar la partida.':'Captura del mismo cierre; no incluye datos que no se transmitieron.')+perElement;
}
function combatView(report,bots){
  const elementScope=combatGroups(report,'Element',bots,'element'),attackScope=combatGroups(report,'Attack',bots,'attack'),recipeScope=combatGroups(report,'Recipe',bots,'recipe');
  const elements=elementScope.groups,attacks=attackScope.groups,recipes=recipeScope.groups,sources=groupsFor('ElementSource',bots);
  const elementData=ELEMENTS.map((l,k)=>({l,k,health:read(report,elements,k,'damage'),shield:read(report,elements,k,'shieldDamage'),casts:read(report,elements,k,'casts')}));
  const sumDamage=sum(elementData,e=>e.health+e.shield),max=Math.max(1,...elementData.map(e=>e.health+e.shield));
  const bars=keys(report,elements).length?`<div class="match-bars">${elementData.sort((a,b)=>b.health+b.shield-a.health-a.shield).map(e=>`<div class="match-bar"><span><i class="element-dot" style="background:${COLORS[e.k]}"></i>${e.l}</span><div class="track" aria-hidden="true"><div class="fill" style="width:${100*(e.health+e.shield)/max}%;background:${COLORS[e.k]}"></div></div><b>${number(e.health+e.shield)} <small>${sumDamage?fmt(100*(e.health+e.shield)/sumDamage,1):'0'} %</small></b></div>`).join('')}</div>`:'';
  const elementTable=keys(report,elements).length?table('Daño elemental',['Elemento','Vida','Escudo','Lanzamientos'],elementData.map(e=>[e.l,number(e.health),number(e.shield),fmt(e.casts)])):missing('El informe no separa el daño elemental de humanos y bots.');
  const sourcesData=SOURCES.map((name,i)=>[name,sum([...ELEMENTS.keys()],e=>damage(report,sources,i*9+e))]);
  const sourceTotal=sum(sourcesData,r=>r[1]);
  if(!elements.includes('element')&&keys(report,elements).length&&sumDamage>sourceTotal)sourcesData.push(['Sin desglose',sumDamage-sourceTotal]);
  const attackRows=keys(report,attacks).map(k=>[k,damage(report,attacks,k),read(report,attacks,k,'casts'),read(report,attacks,k,'kills'),read(report,attacks,k,'healing')]).sort((a,b)=>b[1]-a[1]||b[2]-a[2]);
  const recipeRows=keys(report,recipes).map(k=>[k,damage(report,recipes,k),read(report,recipes,k,'casts')]).sort((a,b)=>b[1]-a[1]||b[2]-a[2]);
  const actors=playerActors(report,bots);
  const classRows=actors.map(k=>[`${CLASSES[k%16]} · Equipo ${Math.floor(k/32)+1}${k%32>=16?' · Bot':''}`,number(damage(report,['actor'],k)),number(metric(report,'actor',k,'damageReceived')),number(metric(report,'actor',k,'shieldAbsorbed')),number(metric(report,'actor',k,'healing')),fmt(metric(report,'actor',k,'kills')),fmt(metric(report,'actor',k,'deaths'))]);
  const scope=bots?'Humanos y bots':'Solo humanos';
  return detailSection('Daño por elemento',bars+elementTable,elementScope.scope+' · daño efectivo a vida y escudos. Una mezcla reparte su daño entre elementos.')+
    `<div class="match-columns">${detailSection('Origen del daño',sourceTotal||(!elements.includes('element')&&sumDamage)?statRows(sourcesData.map(([l,v])=>[l,number(v)])):missing(),scope+' · cada impacto cuenta una vez.')}${detailSection('Absorción de escudo',actors.length&&keys(report,['actorShieldSource']).length?statRows([['Escudo personal',number(sum(actors,k=>metric(report,'actorShieldSource',k*2,'shieldAbsorbed')))],['Barrera',number(sum(actors,k=>metric(report,'actorShieldSource',k*2+1,'shieldAbsorbed')))]]):missing(),scope)}</div>`+
    detailSection('Formas de ataque',table('Formas de ataque',['Ataque','Daño efectivo','Lanzamientos','Bajas','Curación efectiva'],attackRows.map(([k,d,c,b,h])=>[ATTACKS[k],number(d),fmt(c),fmt(b),number(h)])),attackScope.scope+' · las auras pueden causar daño sin un lanzamiento propio.')+
    detailSection('Combinaciones de hechizos',table('Combinaciones',['Combinación','Daño efectivo','Lanzamientos'],recipeRows.map(([k,d,c])=>[recipeName(k),number(d),fmt(c)])),recipeScope.scope+' · daño y lanzamientos por mezcla, sin sumar las aportaciones elementales otra vez.')+
    detailSection('Clases y equipos',table('Clases y equipos',['Clase y equipo','Daño efectivo','Daño recibido (vida)','Daño absorbido (escudo)','Curación','Bajas','Muertes'],classRows),scope+' · valores acumulados por clase, no por individuo.');
}
function progressView(report){
  const economy=[['Oro ganado','goldEarned'],['Oro gastado','goldSpent'],['Subidas de nivel','levels'],['Objetos recogidos','collected']].filter(([,m])=>total(report,m)!==null).map(([l,m])=>[l,number(total(report,m))]);
  const enemyRows=keys(report,['enemy']).sort((a,b)=>a-b).map(k=>{const n=metric(report,'enemy',k,'spawns');return [ENEMIES[k],fmt(n),fmt(metric(report,'enemy',k,'deaths')),n?number(metric(report,'enemy',k,'spawnHealth')/n):'—',number(damage(report,['enemy'],k))];});
  const stageRows=keys(report,['difficulty']).sort((a,b)=>a-b).map(k=>{const n=metric(report,'difficulty',k,'spawns');return [fmt(k),fmt(n),n?number(metric(report,'difficulty',k,'spawnHealth')/n):'—'];});
  const enemyElements=keys(report,['enemyElement']).sort((a,b)=>a-b).map(k=>[`${ENEMIES[Math.floor(k/9)]} · ${ELEMENTS[k%9]}`,number(metric(report,'enemyElement',k,'damageReceived')),number(metric(report,'enemyElement',k,'shieldAbsorbed')),fmt(metric(report,'enemyElement',k,'immuneHits'))]);
  const drops=keys(report,['equipment']).filter(k=>k<TIERS.length).sort((a,b)=>a-b).map(k=>[TIERS[k],fmt(metric(report,'equipment',k,'collected'))]);
  const relics=keys(report,['relic']).sort((a,b)=>a-b).map(k=>[RELICS[k],fmt(metric(report,'relic',k,'collected'))]);
  return `<div class="match-columns">${detailSection('Economía y niveles',statRows(economy),'Acumulado de todos los actores de la partida.')}${detailSection('Equipo y reliquias',statRows([...drops.map(([l,v])=>['Equipo · '+l,v]),...relics.map(([l,v])=>['Reliquia · '+l,v])]),'Objetos y reliquias obtenidos durante esta partida; no es el inventario actual.')}</div>`+
    detailSection('Enemigos',table('Enemigos',['Enemigo','Apariciones','Muertes','Vida inicial media','Daño causado'],enemyRows),'Todas las apariciones y muertes registradas por especie; no aplica el filtro de bots.')+
    detailSection('Progresión de dificultad',table('Progresión',['Nivel de dificultad','Enemigos aparecidos','Vida inicial media'],stageRows),'Apariciones agrupadas por el nivel temporal en el momento de generarse.')+
    detailSection('Daño recibido por enemigos',table('Resistencias por enemigo',['Enemigo / elemento','Vida perdida','Escudo absorbido','Inmunidades'],enemyElements),'Daño efectivo recibido por especie y elemento; una inmunidad indica un impacto sin daño.');
}
function performanceView(report,streams){
  const latest=matchStreams(report,streams),p=pingSummary(latest);
  const perf=[[0,'Enemigos simultáneos',''],[1,'Simulación por paso',' ms'],[2,'FPS comunicados',' FPS'],[3,'Media del p95 de fotograma',' ms']].flatMap(([k,l,u])=>{const n=metric(report,'performance',k,'samples');return n?[[l,fmt(metric(report,'performance',k,'valueSum')/n,2)+u]]:[];});
  if(metric(report,'performance',2,'samples'))perf.push(['Muestras por debajo de 30 FPS',fmt(metric(report,'performance',4,'samples'))]);
  const names={android:'Android',windows:'Windows',other:'Otra plataforma'};
  const conns=latest.filter(s=>s.ping?.samples||s.performance);
  const rows=conns.map(s=>{const f=s.performance,p=s.ping,samples=f?.samples||[];return [esc(s.players.find(p=>p.id===s.reporterId)?.name||`Cliente ${s.reporterId}`),f?names[f.platform]:'—',selectionTime(s.seconds),p?.samples?fmt(p.sumMs/p.samples,1)+' ms':'—',samples.length?fmt(sum(samples,x=>x.fps)/samples.length,1):'—',f?fmt(f.drops):'—',f?fmt(f.resumes):'—',f?selectionTime(f.recoverySeconds):'—',f?fmt(f.reductions):'—'];});
  const sampleDetails=conns.filter(s=>s.performance?.samples.length).map(s=>`<details class="match-gear"><summary>${esc(s.players.find(p=>p.id===s.reporterId)?.name||`Cliente ${s.reporterId}`)} · ${s.performance.samples.length} muestras de rendimiento</summary>${table('Muestras de rendimiento',['Tiempo','FPS','Ping','Calidad reducida'],s.performance.samples.map(x=>[selectionTime(x.second),fmt(x.fps),x.ping==null?'—':fmt(x.ping,1)+' ms',x.reduced?'Sí':'No']))}</details>`).join('');
  return detailSection('Conexión de la partida',p.samples?stats([['Ping medio',fmt(p.mean,1)+' ms'],['Mínimo',fmt(p.min,1)+' ms'],['Máximo',fmt(p.max,1)+' ms'],['Respuestas',fmt(p.samples),fmt(p.reporters)+' conexiones']]):missing('No hay muestras de ping disponibles para esta partida.'),'Media ponderada por respuestas; las conexiones sin muestras no cuentan como 0 ms.')+
    detailSection('Rendimiento del juego',statRows(perf),'Informes acumulados de la partida; no son los FPS del navegador.')+
    detailSection('Conexiones, FPS y reconexiones por cliente',table('Rendimiento por cliente',['Participante','Plataforma','Tiempo registrado','Ping medio (ms)','FPS medios','Cortes','Reconexiones','Recuperación','Calidad reducida'],rows)+sampleDetails,'Última telemetría de cada cliente antes del cierre; puede ser parcial. No se combinan muestras de partidas distintas.');
}

export function renderMatchDetail(report,streams=[],bots=true,section='summary'){
  const players=matchPlayers(report,streams,bots),tabs=[['summary','Resumen'],['players','Jugadores'],['combat','Combate'],...(report.mode==='defense'||keys(report,['enemy','difficulty','equipment','relic']).length?[['progress','Progreso']]:[]),['performance','Rendimiento']];
  if(!tabs.some(([key])=>key===section))section='summary';
  const renderers={summary:()=>summary(report,bots,players),players:()=>playersView(report,streams,bots,players),combat:()=>combatView(report,bots),progress:()=>progressView(report),performance:()=>performanceView(report,streams)};
  return `<div class="match-meta"><div><h3>${MODES[report.mode]} · ${MAPS[report.map]}</h3><span>${esc(report.day)} UTC · v${esc(report.gameVersion)} · ${report.network?'Online':'Local'}</span><small class="match-id">#${esc(report.runId)}</small></div>${tag(report)}</div><div class="match-tabs" role="group" aria-label="Apartados de la partida">${tabs.map(([key,label])=>`<button type="button" data-detail-tab="${key}" aria-controls="match-tab-content" aria-pressed="${section===key}" class="${section===key?'active':''}">${label}</button>`).join('')}</div><div id="match-tab-content" class="match-tab-content" tabindex="0" role="region" aria-label="${tabs.find(([key])=>key===section)[1]}">${renderers[section]()}${report.droppedBuckets||report.continuation?`<p class="match-note match-caution">${report.continuation?'Registro continuado tras recuperar una partida. ':''}${report.droppedBuckets?'El informe omitió métricas por límites de almacenamiento; los desgloses pueden ser parciales.':''}</p>`:''}</div>`;
}
