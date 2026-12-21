import test from 'node:test';
import assert from 'node:assert/strict';
import {parseReport,parseTelemetry} from '../web/model.mjs';
import {renderMatchDetail,matchStreams} from '../web/match-detail.mjs';

const m=(group,key,measure,value)=>({group,key,measure,value});
const base={schemaVersion:1,runId:'a'.repeat(32),revision:7200,gameVersion:'0.29.79',day:'2026-12-19',mode:'defense',map:'bastion',network:true,status:'completed',seconds:120,humans:1,bots:1,difficulty:8,winnerTeam:-1,scores:[0,0],metrics:[]};
const human={slot:1,bot:false,wizardType:1,team:0,healthDamage:100,shieldDamage:20,kills:5,deaths:1,firstDeathSeconds:80,gear:[{slot:3,tier:4,family:3,level:6}],elementSelection:{manualSeconds:50,automaticSeconds:30,unreportedSeconds:5}};
const bot={slot:2,bot:true,wizardType:2,team:0,healthDamage:40,shieldDamage:10,kills:3,deaths:0};
const report=parseReport({...base,survivalPreset:'hard',tuning:{health:125,damage:110},participants:[human,bot],metrics:[
  m('humanElement',7,'damage',100),m('humanElement',7,'shieldDamage',20),m('humanElement',7,'casts',7),m('botElement',3,'damage',40),m('botElement',3,'shieldDamage',10),
  m('humanAttack',0,'damage',100),m('humanAttack',0,'shieldDamage',20),m('humanAttack',0,'casts',7),m('botAttack',1,'damage',40),m('humanRecipe',8,'damage',100),m('humanRecipe',8,'shieldDamage',20),m('humanRecipe',8,'casts',7),
  m('humanElementSource',7,'damage',100),m('humanElementSource',7,'shieldDamage',20),m('actor',1,'damage',100),m('actor',1,'shieldDamage',20),m('actor',1,'healing',23),m('actor',1,'shieldAbsorbed',12),m('actorShieldSource',2,'shieldAbsorbed',9),m('actorShieldSource',3,'shieldAbsorbed',3),m('actor',18,'damage',40),m('actor',18,'shieldDamage',10),
  m('total',0,'damage',500),m('total',0,'healing',23),m('total',0,'goldEarned',300),m('total',0,'goldSpent',80),m('total',0,'manualSelectionSeconds',50),m('total',0,'automaticSelectionSeconds',30),
  m('enemy',4,'spawns',6),m('enemy',4,'deaths',5),m('enemy',4,'spawnHealth',1800),m('enemy',4,'damage',70),m('enemyElement',4*9+7,'damageReceived',90),m('difficulty',8,'spawns',6),m('difficulty',8,'spawnHealth',1800),m('equipment',4,'collected',1),m('relic',0,'collected',2),m('performance',2,'samples',2),m('performance',2,'valueSum',110)]});
const {humans,bots,difficulty,winnerTeam,scores,metrics,...session}=base;
const telePlayer={id:4,name:'<img src=x onerror=alert(1)>',team:0,bot:false,wizardType:1,kills:5,deaths:1,alive:true,health:[0,0,0,0,0,0,0,100,0],shield:[0,0,0,0,0,0,0,20,0]};
const perf={platform:'android',drops:1,resumes:1,recoverySeconds:3,reductions:1,samples:[{second:100,fps:50,ping:30,reduced:true},{second:110,fps:60,ping:null,reduced:false}]};
const telemetry=parseTelemetry({...session,reporterId:4,players:[telePlayer],ping:{samples:2,sumMs:60,minMs:20,maxMs:40},performance:perf,updatedAt:2});

test('acepta los informes recientes de Supervivencia y los campos públicos del participante',()=>{
  assert.equal(report.survivalPreset,'hard');assert.equal(report.participants[0].gear[0].tier,4);
  for(const extra of [{survivalPreset:'invalid'},{tuning:{health:151,damage:100}},{tuning:{health:100,damage:100,uid:'private'}},{mode:'arena',survivalPreset:'hard'}])assert.throws(()=>parseReport({...base,...extra}),/Supervivencia inválida/);
  for(const p of [{...human,firstDeathSeconds:121},{...human,deaths:0},{...human,gear:[...human.gear,...human.gear]},{...human,gear:[{...human.gear[0],level:11}]},{...human,gear:[{...human.gear[0],uid:'private'}]}])assert.throws(()=>parseReport({...base,participants:[p]}),/Participante inválido/);
  assert.throws(()=>parseReport({...base,uid:'private'}),/Cabecera inválida/);
  assert.doesNotThrow(()=>parseReport(base));
});
test('el resumen, los jugadores, el combate y el progreso pertenecen a la partida seleccionada',()=>{
  const summary=renderMatchDetail(report,[telemetry],false);
  assert.match(summary,/Daño efectivo<\/span><span class="metric-info" aria-hidden="true">i<\/span><\/summary><p>[^<]*<\/p><\/details><b>120<\/b>/);assert.match(summary,/Bajas de jugadores<\/span><span class="metric-info" aria-hidden="true">i<\/span><\/summary><p>[^<]*<\/p><\/details><b>5<\/b>/);assert.match(summary,/Dificultad alcanzada<\/span><span class="metric-info" aria-hidden="true">i<\/span><\/summary><p>[^<]*<\/p><\/details><b>8<\/b>/);assert.match(summary,/125 %/);assert.match(summary,/Curación efectiva/);
  assert.match(renderMatchDetail(report,[],true),/Daño efectivo<\/span><span class="metric-info" aria-hidden="true">i<\/span><\/summary><p>[^<]*<\/p><\/details><b>170<\/b>/);
  const players=renderMatchDetail(report,[telemetry],false,'players');
  assert.match(players,/Jugador 1/);assert.doesNotMatch(players,/Bot 2/);assert.match(players,/Primera muerte/);assert.match(players,/Mítico · Fuego · \+6/);assert.match(players,/Daño hostil por elemento/);assert.match(players,/&lt;img/);assert.doesNotMatch(players,/<img src=/);
  assert.match(renderMatchDetail(report,[],true,'players'),/Bot 2/);
  const combat=renderMatchDetail(report,[],false,'combat');assert.match(combat,/Origen del daño/);assert.match(combat,/Formas de ataque/);assert.match(combat,/Combinaciones de hechizos/);assert.match(combat,/100 %/);assert.match(combat,/Escudo personal/);assert.match(combat,/Barrera/);
  const progress=renderMatchDetail(report,[],true,'progress');for(const term of ['Oro ganado','300','Tanque','Progresión de dificultad','Reliquia · Potencia','Equipo · Mítico','Tanque · Fuego'])assert.ok(progress.includes(term),term);
});
test('telemetría del cierre y muestras de rendimiento no se cruzan ni duplican',()=>{
  const earlier={...telemetry,revision:7140,seconds:119,status:'playing',updatedAt:1,ping:{samples:1,sumMs:20,minMs:20,maxMs:20}};
  const other={...telemetry,runId:'b'.repeat(32),reporterId:6,ping:{samples:1,sumMs:999,minMs:999,maxMs:999}};
  const future={...telemetry,revision:7260,seconds:121,reporterId:7}; const different={...telemetry,map:'classic',reporterId:8};
  assert.deepEqual(matchStreams(report,[earlier,telemetry,other,future,different]),[telemetry]);
  const html=renderMatchDetail(report,[earlier,telemetry,other,future,different],true,'performance');
  assert.match(html,/Ping medio<\/span><b>30 ms<\/b>/);assert.match(html,/55 FPS/);assert.match(html,/Reconexiones/);assert.match(html,/2 muestras de rendimiento/);assert.doesNotMatch(html,/999 ms/);assert.doesNotMatch(html,/<img src=/);
  const players=renderMatchDetail(report,[earlier,other],true,'players');assert.doesNotMatch(players,/Daño hostil por elemento/);
  for(const invalid of [{...perf,resumes:2},{...perf,platform:'<script>'},{...perf,samples:[{second:1,fps:-1,ping:0,reduced:false}]},{...perf,samples:Array(241).fill(perf.samples[0])}])assert.throws(()=>parseTelemetry({...session,players:[telePlayer],reporterId:4,performance:invalid}),/Rendimiento inválido/);
});
test('los registros antiguos muestran sus totales, sin inventar participantes o telemetría',()=>{
  const legacy=parseReport({...base,metrics:[m('total',0,'damage',90),m('element',7,'damage',90),m('attack',0,'damage',90),m('recipe',8,'damage',90)]});
  assert.match(renderMatchDetail(legacy,[],false),/Daño a vida<\/dt><dd>90<\/dd>/);
  assert.match(renderMatchDetail(legacy,[],false,'combat'),/Todos los actores · informe sin separación de humanos y bots/);
  assert.match(renderMatchDetail(legacy,[],true,'players'),/No se guardó un desglose individual/);
  assert.match(renderMatchDetail(legacy,[],true,'performance'),/No hay muestras de ping disponibles/);
  const partial={...report,droppedBuckets:6,participantsPartial:true};assert.match(renderMatchDetail(partial,[],true,'players'),/Desglose parcial/);assert.match(renderMatchDetail(partial,[],true,'combat'),/omitió métricas/);
  const pvp={...base,mode:'duel',map:'classic',winnerTeam:1,scores:[2,5]};assert.match(renderMatchDetail(pvp,[],true),/Equipo 2/);assert.match(renderMatchDetail(pvp,[],true),/Marcador 2 – 5/);assert.doesNotMatch(renderMatchDetail(pvp,[],true),/data-detail-tab="progress"/);
});

test('el detalle identifica las partidas locales y mantiene las advertencias dentro de la región desplazable',()=>{
  const html=renderMatchDetail({...report,network:false,droppedBuckets:1},[],true);
  assert.match(html,/· Local<\/span>/);
  assert.doesNotMatch(html,/· Online<\/span>/);
  assert.match(html,/id="match-tab-content"[^>]+role="region" aria-label="Resumen"/);
  assert.ok(html.indexOf('match-caution')>html.indexOf('id="match-tab-content"'));
});
