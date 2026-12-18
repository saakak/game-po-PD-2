// Offline production only. See ASSETS.md for the source archives and licenses.
// node Tools/Foley.mjs --audition bear_01 swish-4 Punch_heavy0
import fs from 'node:fs';
import path from 'node:path';
import {OggVorbisDecoder} from '../artifacts/foley/node_modules/@wasm-audio-decoders/ogg-vorbis/index.js';
const source='artifacts/foley', bank='Assets/Audio/Foley', hz=44100;
const decoder=new OggVorbisDecoder();
await decoder.ready;
const clamp=(v,min,max)=>Math.max(min,Math.min(max,v));
const frames=ms=>Math.round(ms*hz/1000);
const fade=(x,len)=>.5-.5*Math.cos(Math.PI*clamp(x/len,0,1));
function wav(buf) {
  if(buf.toString('ascii',0,4)!=='RIFF')throw Error('Missing RIFF header');
  let sampleRate,n,code,step;
  for(let i=12;i+8<=buf.length;){
    const type=buf.toString('ascii',i,i+4),size=buf.readUInt32LE(i+4);i+=8;
    if(type==='fmt '){
      code=buf.readUInt16LE(i);n=buf.readUInt16LE(i+2);sampleRate=buf.readUInt32LE(i+4);step=buf.readUInt16LE(i+14)>>3;
    }
    if(type==='data'){
      const mono=new Float32Array(size/(step*n));
      for(let j=0;j<mono.length;j++)for(let ch=0;ch<n;ch++,i+=step)
        mono[j]+=(code===3 ? buf.readFloatLE(i):buf.readIntLE(i,step)/Math.pow(2,step*8-1))/n;
      return {sampleRate,mono};
    }
    i+=size+(size&1);
  }
  throw Error('Missing PCM data');
}
function save(file,pcm,rate=hz) {
  const b=Buffer.alloc(44+2*pcm.length);
  b.write('RIFF');b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8);
  b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(1,22);
  b.writeUInt32LE(rate,24);b.writeUInt32LE(rate*2,28);b.writeUInt16LE(2,32);b.writeUInt16LE(16,34);
  b.write('data',36);b.writeUInt32LE(pcm.length*2,40);
  pcm.forEach((v,i)=>b.writeInt16LE(Math.round(clamp(v,-1,1)*32766),44+i*2));
  fs.writeFileSync(file,b);
}
const catalogue=new Map();
for(const pack of ['sword_-_starninjas_1','sword_clash_-_starninjas_0','bear','impact-sounds','rpg-audio','swishes','150gameeffectsounds']){
  const dir=path.join(source,pack);
  for(const entry of fs.readdirSync(dir,{recursive:true}).sort()){
    if(!/\.(ogg|wav)$/i.test(entry)||entry.includes('__MACOSX'))continue;
    let key=path.parse(entry).name;
    if(key.startsWith('._')||key==='Preview') continue;
    if(pack==='150gameeffectsounds'){
      if(!/_s0[678]$/.test(key))continue;
      key=key.replace(/ Spell Impact /i,'').replace(/_s\d\d$/,'');
    }
    key=key.replace(/^impact/,'').replace('_00','');
    catalogue.set(key,path.join(dir,entry));
  }
}
for (let i=1;i<=4;i++)catalogue.set('chime'+i,path.join(source,'fields','bell'+i+'.wav'));
const library=new Map();
async function read(key) {
  if(library.has(key))return library.get(key);
  const file=catalogue.get(key);
  if(!file)throw Error('No source: '+key);
  const raw=fs.readFileSync(file);
  let clip;
  if(file.endsWith('.ogg')){
    const {channelData:cc,sampleRate}=await decoder.decodeFile(raw);
    const mono=new Float32Array(cc[0].length);
    for(const c of cc) for(let j=0;j<mono.length;j++)mono[j]+=c[j]/cc.length;
    clip={sampleRate,mono};await decoder.reset();
  } else clip=wav(raw);
  library.set(key,clip);
  return clip;
}
function metrics(pcm){
  let peak=0,sum=0,window=0,best=0;
  let length=frames(150);
  for(let i=0;i<pcm.length;i++){
    peak=Math.max(peak,Math.abs(pcm[i]));
    sum+=pcm[i]**2;window+=pcm[i]**2;
    if(i>=length)window-=pcm[i-length]**2;
    best=Math.max(best,window);
  }
  return {peak,rms:Math.sqrt(sum/pcm.length),attack:Math.sqrt(best/length)};
}
// Each layer has an onset, trim, pitch, body, low-pass corner, length and optional swell.
// Resample from source each time. Align the recorded transient rather than leading silence.
async function layer([name,delay=0,gain=1,pitch=1,ms=1200,cut=7400,skip=0,rise=1]) {
  const {mono,sampleRate}=await read(name);
  const backwards=pitch<0,rate=Math.abs(pitch)*sampleRate/hz;
  let start=Math.round(skip*sampleRate/1000);
  const onset=metrics(mono).peak*.025;
  while(start<mono.length && Math.abs(mono[start])<onset)start++;
  start=Math.max(0,start-Math.round(sampleRate*.0035));
  const len=Math.min(frames(ms),Math.floor((mono.length-start-1)/rate));
  if(len<frames(8))throw Error('Too short: '+name);
  const tail=Math.min(len*.44,frames(ms<300?42:135));
  const pcm=new Float32Array(len);
  let hp=0,lp=0,lp2=0;
  const hi=1-Math.exp(-2*Math.PI*48/hz),lo=1-Math.exp(-2*Math.PI*cut/hz);
  for(let i=0;i<len;i++){
    const p=start+(backwards ? len-1-i:i)*rate,j=Math.floor(p);
    const s=mono[j]+(mono[j+1]-mono[j])*(p-j);
    hp+=(s-hp)*hi;lp+=(s-hp-lp)*lo;lp2+=(lp-lp2)*lo;
    pcm[i]=lp2*fade(i,frames(rise))*fade(len-1-i,tail);
  }
  const m=metrics(pcm);
  return {pcm,offset:frames(delay),gain:gain/Math.max(m.peak*.14,m.attack,.0001)};
}
function tailTrim(pcm) {
  let n=pcm.length;
  while(n>frames(55)&&Math.abs(pcm[n-1])<.0009)n--;
  return pcm.subarray(0,n+frames(20));
}
async function mix(specs,space=.06) {
  const parts=[];
  for(const spec of specs) parts.push(await layer(spec));
  let out=new Float32Array(Math.max(...parts.map(p=>p.offset+p.pcm.length))+frames(168));
  for (const {pcm,gain,offset} of parts) {
    for(let i=0;i<pcm.length;i++)out[i+offset]+=pcm[i]*gain;
  }
  // Diffuse, short early reflections. No synthetic oscillators or white noise.
  if(space)for(const [ms,k] of [[43,1],[59,-.76],[79,.68],[103,-.55],[138,.34],[161,.19]]){
    const d=frames(ms);
    for(let i=out.length-1;i>=d;i--)out[i]+=out[i-d]*k*space;
  }
  const level=.14/metrics(out).attack;
  for(let i=0;i<out.length;i++) out[i]=.716*Math.tanh(out[i]*level/.716);
  out=tailTrim(out);
  const {peak,rms,attack}=metrics(out);
  if(!Number.isFinite(peak)||peak>.72||attack<.065||rms<.02)throw Error('bad level '+JSON.stringify(specs[0]));
  return out;
}
function audition(clips,gap=180) {
  // 22050 Hz copy for comparisons only.
  const pcm=[];
  for(const clip of clips){
    for(let i=0;i<clip.length-1;i+=2)pcm.push((clip[i]+clip[i+1])*.5);
    for(let i=0;i<frames(gap)/2;i++)pcm.push(0);
  }
  save(source+'/audition.wav',pcm,hz/2);
}
if(process.argv[2]==='--audition'){
  const clips=[];
  for(const key of process.argv.slice(3)){
    const pcm=await mix([[key,0,1,1,1200]],0);
    clips.push(pcm);console.log(key,Math.round(1000*pcm.length/hz));
  }
  audition(clips);decoder.free();process.exit();
}

if(process.argv[2]==='--levels'){
  for(const key of process.argv.slice(3)){
    const {mono,sampleRate}=await read(key);
    const step=Math.round(.04*sampleRate),rms=[];
    for(let i=0;i<Math.min(mono.length,sampleRate*2);i+=step)rms.push(metrics(mono.subarray(i,i+step)).rms);
    console.log(key.padEnd(16),rms.map(v=>(" .:=+*e$#@"[Math.floor(v/Math.max(...rms)*9)])).join(''),rms.indexOf(Math.max(...rms))*40);
  }
  decoder.free();process.exit();
}

// Offsets in milliseconds measured at the main transient of each field recording.
const accents={
  Earth:[480,520,480,280,960],Wind:[520,920,400,1240,240],Fire:[520,840,480,200,400],
  Water:[560,1040,480,480,600],Lightning:[480,960,640,1080,1080],
  Ice:[480,520,480,480,280],Plant:[320,760,600,680,600],Healing:[600,480,1040,400,560]
};
function element(name,delay=0,level=1,pitch=1,ms=580,lead=100,cut=5200){
  const [,kind,n]=name.match(/(\D+)(\d+)/);
  return [name,delay,level,pitch,ms,cut,Math.max(0,accents[kind][n-1]-lead*Math.abs(pitch)),8];
}
const whoosh=(n,v=1,p=1,t=0)=>['swish-'+n,t,v,p,290,7400];
const earth=(n,t=0,g=1,p=1)=>element('Earth'+n,t,g,p,560,64,2700);
const bite=(n,t=70,v=.75,p=1)=>['Punch_heavy'+n,t,v,p,310,5000];
const ring=(t=0,g=.55,p=1)=>['Mining2',t,g,p,690,4800];
const mixes=new Map();
async function fx(name,layers,space=.05){
  if(mixes.has(name))throw Error('Duplicate '+name);
  mixes.set(name,await mix(layers,space));
}
async function set(name,make,n=3,space=.05){
  for(let i=0;i<n;i++)await fx(name+(i?'.'+(i+1):''),make(i,[1,.964,1.043,.992][i]),space);
}
// node Tools/Foley.mjs --mastery
// Movement only. The game adds contact at 100–108 ms and handles spikes separately.
if(process.argv[2]==='--mastery'){
  if(process.argv.length!==3)throw Error('Use --mastery alone');
  // A strapped wooden shield lunges forward, with a short ring from its rim.
  await set('bash',(i,p)=>[
    ['beltHandle'+(i+1),0,.46,.91*p,155,3700,74],
    ['Wood_heavy'+i,9+i*6,.89,.73*p,148,2200],
    ['swish-'+[6,9][i],0,.91,.77*p,182,4600],
    ['sword_clash.'+[3,7][i],24+i*7,.49,.59*p,297,3950,113],
    ['cloth'+(i+1),0,.41,.8*p,178,3200]
  ],2,.046);
  // Two paw beats under a close, breathy snarl. Leave the bite to the hit cue.
  await set('rush',(i,p)=>[
    ['bear_0'+(i+1),0,1.14,.91*p,462,3850,165+i*37,9],
    ['footstep_grass'+i,0,.62,.68*p,130,3200],
    ['footstep_grass'+(2-i),66+i*9,.44,.77*p,144,2950],
    ['swish-'+[8,4][i],0,.69,.78*p,184,3600],
    ['cloth'+(3-i),12,.36,.78*p,191,3900]
  ],2,.029);
  // Spring release, bolt flight, then the softer scrape of the backward step.
  await set('spring-bolt',(i,p)=>[
    ['creak'+(i+1),0,.57,1.86*p,116,6100,i?38:365],
    i ? ['metalClick',6,.63,1.08,141,6800,229] : ['metalLatch',3,.7,1.32,126,7600,31],
    ['Wood_light'+(i+1),17+i*4,.64,1.14*p,119,5800],
    ['swish-'+(11+i),21,.95,1.21*p,108,8100],
    ['cloth'+(i+1),122+i*12,.53,.84*p,193,4200],
    ['footstep_grass'+(i+1),158+i*10,.39,.79*p,125,3450]
  ],2,.034);
  decoder.free();
  const allowed=['bash','bash.2','rush','rush.2','spring-bolt','spring-bolt.2'];
  if(mixes.size!==allowed.length || !allowed.every(k=>mixes.has(k)))throw Error('Unexpected mastery bank');
  for(const name of allowed)save(path.join(bank,name+'.wav'),mixes.get(name));
  for(const name of [...allowed,'guard','shield','sword','claw','bear-command','bolt','hook','impact']){
    const {mono}=wav(fs.readFileSync(path.join(bank,name+'.wav')));
    const {peak,rms,attack}=metrics(mono);
    const db=x=>(20*Math.log10(x)).toFixed(1);
    console.log(name,Math.round(mono.length*1000/hz)+'ms', 'peak',db(peak),'RMS',db(rms),
      'max150',db(attack),'first100',db(metrics(mono.subarray(0,frames(100))).rms),
      'next80',db(metrics(mono.subarray(frames(100),frames(180))).rms),'dBFS');
  }
} else {
// Melee, hook and companion. Blade and miss stay separate from impact and deflection.
await set('sword',(i,p)=>[whoosh([6,7,9][i],.98,.95*p),['sword.'+[1,5,7][i],8,.74,.77*p,338,5150,25],
  ['cloth'+(i+1),0,.38,.84,210,4000],['drawKnife1',0,.21,1.22*p,185,4700,115]]);
// At high shield charge every swing can be a critical. Keep its extra
// weight, but alternate the edge, direction and timing instead of a fixed chime.
for(const [i,[air,blade,rate,cut,delay]] of [
  [5,3,.70,4100,31],[9,9,.63,4650,42],[8,4,.78,3900,36],
  [1,6,.71,4770,24],[7,10,.64,4190,46],[4,2,.81,4660,39]
].entries()){
  const transient=i%2 ? ['Metal_light'+i%3,delay+29,.20,.74,145,3410] :
                         ['sword_clash.'+(1+i),delay+26,.22,.71,152,3290];
  await fx('critical'+(i?'.'+(i+1):''),[
    whoosh(air,.83,rate+.05),['cloth'+(i%3+1),1,.40,.77,166,2900],
    ['sword.'+blade,delay,.57,rate,225,cut,31],
    ['Soft_heavy'+i%3,delay+28,.97,.69+.05*(i%3),188,1700],transient,
    ['Wood_medium'+i%3,delay+26,.56,.67,131,4100]
  ],.059);
}
await set('impact',(i,p)=>[bite(i,3,1,.86*p),['chop',6,.44,.67*p,130,4500],
  element('Earth'+(i+1),0,.27,1.63*p,190,20,4400),['cloth'+(i+1),13,.31,1.18*p,165,4900]],4,.027);
// Material is chosen on the hit, independently of the attack or caster.
await set('impact-iron',(i,p)=>[bite(i,3,.85,.78*p),['Metal_medium'+i,0,.62,.75*p,204,3480],
  ['sword_clash.'+[2,4,9][i],8,.46,.54*p,255,3980],['Plank_medium'+i,10,.63,.79,185,3050]],3,.062);
await set('impact-rock',(i,p)=>[bite(i,5,.88,.79*p),['Plank_medium'+i,4,.64,.75,170,2760],
  element('Earth'+[2,3,5][i],0,.88,1.58*p,312,29,3950),['Mining'+i,8,.24,.63*p,156,2920]],3,.047);
await set('impact-bone',(i,p)=>[bite(i,0,.81,.81),['Wood_light'+i,6,.36,1.13*p,146,4490],
  ['chop',5,.69,.78*p,145,5110],['Wood_heavy'+i,0,.45,.94,182,3310],['Wood_medium'+i,32+i*6,.4,1.47*p,126,4150]],3,.038);
await set('impact-echo',(i,p)=>[bite(i,2,.86,.82),element('Ice'+(i+1),3,.38,1.16*p,220,15,4380),
  ['Glass_medium'+i,3,.36,.83*p,329,5500],['Glass_light'+i,44,.17,.9*p,174,4570],
  element('Wind'+[2,5,3][i],0,.44,1.51*p,301,36,2750),ring(6,.19,.84*p)],3,.077);
await set('miss',(i,p)=>[whoosh(i+2,1,1.03*p),['cloth'+(i+1),0,.33,1.57,136,3800]],3,.022);
await set('guard',(i,p)=>[['beltHandle'+(i+1),0,.66,.72*p,205,5900],['Wood_heavy'+i,25,.72,.92],['clothBelt',0,.67,1.34,190]],2);
await set('shield',(i,p)=>[['sword_clash.'+[2,3,6][i],0,.88,.68*p,446,5590],ring(4,.48,.54*p),
  ['Plank_medium'+i,7,.98,.79,310,3300],['Wood_heavy'+i,5,.44,.72,194,2250],['metalLatch',58,.40,1.25,145,4100]],3,.087);
await fx('counter',[whoosh(9,1,1.1),['sword.10',0,.68,.88,293,5300],bite(1,73,1),ring(78,.20,1.33)]);
await set('bolt',(i,p)=>[['metalClick',2,.52,1.16*p,210,5100],['Wood_light'+i,8,.67,.67*p],
  whoosh(10+i,1,1.45*p,13),['creak1',0,.29,2.1,130,3400]]);
await set('hook',(i,p)=>[['metalLatch',0,.81,.94*p],whoosh(7+i,1,.8*p,14),
  ['handleCoins',63,.53,.74,238,4400,90],['beltHandle2',97,.43,.69,160],['sword_clash.8',152,.64,.59*p,234,4200],
  ['Wood_heavy'+i,187,.79,.78],['creak2',176,.3,1.44,226,2900]],2,.078);
await fx('trap',[['metalLatch',0,.82,1.27],['metalClick',39,.7,.86],['chop',51,.65,1.27],bite(1,49,.78),ring(44,.35,1.44)]);
await set('thorn',(i,p)=>[element('Plant'+[1,3,5][i],0,.95,1.32*p,370,76),
  ['Wood_medium'+i,52,.8,1.13],['footstep_grass'+i,5,.67,1.2],whoosh(8+i,.64,1.08*p)]);
await set('claw',(i,p)=>[['bear_0'+(i%2+1),0,.48,1.34*p,368,3200,95,12],
  ['cloth'+(i+1),10,.69,.86],whoosh(5+i,.91,.72*p),bite(i,87,.83,.72),['chop',90,.35,.77]]);
await set('maul',(i,p)=>[['bear_02',0,.86,.94*p,529,3300,i*150,10],whoosh(12-i,1,.62),
  bite(i,102,.9,.76),earth(4,61,.64,1.45),['Wood_heavy'+i,96,.68,.72]],2);
await fx('roar',[['bear_02',0,1,.81,1610,3600],element('Wind5',0,.37,.62,1370,190,950),['bear_01',58,.35,.66,1090,2200]],.12);
await fx('bear-command',[['bear_01',0,1,1.19,567,3700],['footstep_grass2',24,.66,.7],['beltHandle1',42,.28,.7]]);
await fx('bear-return',[element('Plant3',0,.59,1.18,658,236),['bear_02',135,.64,1.14,520,2800,340,65],
  element('Healing2',25,.23,1.23,723,300)],.14);
await fx('teleport',[element('Wind2',0,.8,-1.7,218,58),element('Plant1',109,.68,1.33,469),
  ['footstep_grass4',160,.59,.79],element('Water3',120,.35,1.6,492)],.11);
await fx('dragon',[element('Fire5',0,.81,.72,1050,182),['bear_02',64,.94,.52,1530,2700],
  earth(1,151,.37,.87),ring(51,.22,.46)],.1);
await set('dragon-breath',(i,p)=>[element('Fire'+[1,3,5][i],0,1,.94*p,625,93),
  element('Wind3',0,.61,1.25*p,430,121),['bear_02',0,.24,.68,460,2100,246,18]]);
// Three quiet element inputs and ten deliberate cast signatures.
await set('orb-shot',(i,p)=>[element('Water'+[1,4,5][i],4,.63,1.71*p,278,75),
  ['Bell_heavy'+i,0,.62,1.25*p,315,2600],whoosh(i+2,.88,1.05),['Glass_light'+i,62,.32,.69]]);
await fx('frost',[['Glass_medium2',0,.46,.88,274,4300],element('Ice4',0,.75,1.84,235,41)]);
await fx('lightning',[element('Lightning3',0,.84,1.47,246,39),['metalClick',8,.36,1.6,165,4200]]);
await fx('fire',[element('Fire4',0,1,1.24,285,58),whoosh(5,.45,.77)]);
await fx('QQQ_FrostTouch',[element('Ice1'),element('Ice2',106,.52,1.21,715),['Glass_light3',176,.29,.88],['Glass_light1',286,.21,1.16]],.11);
await fx('WWW_VoidSphere',[element('Wind5',0,.8,-.81,223),['Bell_heavy3',90,.68,.46,875,2100],element('Lightning2',153,1,.66,921,86),earth(3,124,.42,.8)],.15);
await fx('EEE_AbyssGaze',[element('Fire1',0,.75,.65,921,166),['bear_01',0,.36,.52,975,1200,154,95],
  element('Healing3',154,.47,-.79,662),['Bell_heavy0',85,.42,.74,732]],.12);
await fx('QQW_ShadowShroud',[element('Ice5',0,.55,-1.3,250),element('Wind1',23,.82,.78,906,244),['clothBelt',153,.51,.73],element('Water5',136,.29,.85,693,239)],.16);
await fx('WEE_HeavenlyWrath',[element('Lightning1',0,.81,1.3,497),element('Fire3',125,.6,1.02,586),element('Lightning2',262,.93,.91,897),ring(157,.22,.92)],.12);
await fx('QWE_TitanEye',[['Bell_heavy1',6,.54,.79,1273],earth(5,12,.84,.76),['Bell_heavy1',202,.32,1.185,989],element('Water2',165,.37,.86,835)],.13);
await fx('QQE_MoltenArmor',[['metalPot3',0,.92,.6,430],element('Ice2',0,.83,.85,650),element('Fire2',151,.65,.85,702),ring(187,.34,.56)],.074);
await fx('QWW_PhantomDouble',[element('Wind4',0,.85,1.26,476),element('Water3',85,.67,.87,501),element('Wind4',226,.62,1.58,491),['Glass_light1',274,.27,.87]],.18);
await fx('WWE_StormSurge',[element('Lightning4',0,.86,1.45,464),element('Lightning2',117,.66,1.17,690),element('Wind2',205,.59,.97,700),element('Fire4',262,.84,.62,686)],.15);
await fx('QEE_LavaSeal',[earth(3),element('Fire3',70,.65,.67,1030),element('Water4',91,.67,.56,820),element('Earth1',260,.38,1.12,624)],.081);
await fx('phantom-strike',[element('Wind1',0,.69,1.71,321,58),whoosh(4,.73,1.4),['Glass_light1',39,.27,.77]],.15);


// Enemy families. Use a short tell for a reserved area, a separate release on damage.
const steel=(n,t=0,g=.75,p=.74)=>['sword_clash.'+n,t,g,p,283,5000];
const scrape=(n,t=0,g=.7,p=.77)=>['sword.'+n,t,g,p,281,4900];
const growl=(n,t=0,g=.82,p=1,ms=443)=>['bear_0'+n,t,g,p,ms,2850,92,12];
const bell=(n,t=0,g=.72,p=.66)=>['Bell_heavy'+n,t,g,p,687,2700];
const leaf=(n,t=0,g=.67,p=1)=>['footstep_grass'+n,t,g,p,279,6000];
const bone=(n,t=0,g=.91,p=1)=>['Wood_medium'+n,t,g,p,212];
const e=element;
const foe=async (name,attack,special,release)=>{
  await set(name+'-attack',attack,2);
  if(special)await fx(name+'-skill',special,.104);
  if(release)await fx(name+'-release',release,.087);
};
await foe('GraveWalker',(i,p)=>[whoosh(i+4,1,.75*p),['cloth'+(i+2),7,.75,.66],e('Plant1',0,.52,.86*p,239,82),bone(i,89,.63,.64)]);
await foe('BoneHoplite',(i,p)=>[bone(i+1,0,.8,p),bone(i,49,.68,1.26),scrape(6+i,21,.71,1.42),whoosh(10+i,.81,.9)],
  [bone(4),bone(2,89),steel(1,98,.58,.64),bone(3,154,.61,1.17)]);
await foe('ChthonicArcher',(i,p)=>[['creak3',0,.57,1.82*p,142],bone(i+3,28,.65,.82),whoosh(i+2,1,1.53*p,30)],
  [whoosh(3,.9,1.48),bone(2),whoosh(10,.94,1.36,103),bone(1,106,.84,.83),whoosh(7,.85,1.55,185)]);
await foe('TartarusPriest',(i,p)=>[e('Water'+(i+3),0,.87,1.23*p,386,87),bell(i,31,.6,.77*p),leaf(i,93,.59,.78)],
  [e('Healing5',0,.6,.84,695,208),bell(4,46,.65,.83),bell(4,156,.46,1.246)]);
await foe('ShadowHound',(i,p)=>[growl(i+1,4,1,1.55*p,277),whoosh(i+8,.81,1.31),bite(i,88,.62,1.52)],
  [e('Wind2',0,.83,1.54,367),growl(2,49,.99,1.21)]);
await foe('StoneColossus',(i,p)=>[earth(i+2,3,1,.78*p),bone(i,41,.78,.58),whoosh(7,.48,.51)],
  [e('Earth3',0,.9,-.85,410,97),bell(1,55,.43,.32)],
  [earth(1,0,.89,.76),earth(4,155,.71,1.24),bite(2,72,1,.54)]);
await foe('BusinessCreep',(i,p)=>[['handleCoins2',8,.69,.97*p,288],['dropLeather',0,.63,1.15],whoosh(1+i,.94,1.31)],
  [['clothBelt2',0,.72,.84],e('Wind5',20,.84,1.47,366),['handleCoins',63,.6,1.11,340]]);
await foe('GorgonSnake',(i,p)=>[leaf(i+2,0,.83,1.3),e('Water'+(i+1),0,.88,1.61*p,283,71),['drawKnife1',32,.59,1.31,184]],
  [e('Water4',0,.76,1.28),e('Plant2',68,.71,1.18,339),leaf(2,131,.73,1.36)]);
await foe('CursedKnight',(i,p)=>[scrape(3+i,0,.94,.64*p),['Wood_heavy'+i,73,.8,.68],whoosh(i+5,.88,.71)],
  [scrape(10,0,.81,.54),['creak3',0,.68,.78,411],ring(139,.43,.62)],
  [steel(6,76,.99,.64),whoosh(12,1,.69),bite(3,82,.94,.9)]);
await foe('OssuaryCaller',(i,p)=>[bone(3,8,.69,1.48),bone(2-i,44,.68,1.12*p),bone(4,86,.88,.77),e('Wind5',0,.64,1.67,267)],
  [e('Wind4',0,.7,-1.19,278),bone(2,3,.75,1.51),bone(4,97,.7,1.33),bone(0,177,.79,1.62)],
  [bone(0,0,.93,.91),earth(1,20,.96,1.28),bone(2,106,.91,.92),bone(3,202,.66,1.08)]);
await foe('EmberImp',(i,p)=>[e('Fire'+(i+3),0,.9,1.64*p,281,69),['chop',51,.61,1.51],leaf(i,30,.53,1.5)]);
await foe('IronReaver',(i,p)=>[steel(4+i,59,.8,.57*p),e('Fire4',0,.64,1.24,322),whoosh(9+i,1,.67)],
  [scrape(7,0,1,.52),e('Fire5',0,.61,-1.19,308)],
  [steel(2,57,1,.51),e('Fire1',0,1,.85,645),bite(1,83,.92,.79)]);
await foe('CinderMage',(i,p)=>[e('Fire'+[1,5][i],0,.95,1.28*p,451),ring(32,.26,.81),leaf(1,78,.59)],
  [e('Wind1',0,.88,-1.19,340),e('Fire3',53,.51,1.11,407,181)],
  [e('Fire2',0,1,.92,815),e('Lightning1',13,.51,1.32,378),earth(4,101,.48,1.13)]);
await foe('LavaGolem',(i,p)=>[earth(3+i,0,.91,.77*p),e('Fire'+(i+3),24,.68,.63,482),bite(i,56,.74,.57)],
  [e('Water4',0,.62,.56,515),e('Earth3',0,.8,-.81,371)],
  [earth(4,0,1,.67),e('Fire5',80,.83,.68,751),e('Water2',116,.41,.81)]);
await foe('FallenSentinel',(i,p)=>[scrape(7+i,0,.79,1.18*p),whoosh(i+7,.89,1.04),bell(i+1,81,.44,1.22)]);
await foe('HaloArcher',(i,p)=>[whoosh(1+i,.99,1.35),e('Wind1',0,.61,1.61*p,277,59),['Glass_light'+i,19,.4,1.12]],
  [['creak1',5,.58,1.68,276],bell(0,3,.78,1.21),bell(0,86,.44,1.82)],
  [e('Wind5',0,1,1.32,472),e('Ice1',0,.61,1.38,398),bell(0,94,.42,1.15)]);
await foe('DuskSeraph',(i,p)=>[e('Wind'+(i+1),0,.9,1.21*p,433),['Glass_heavy'+i,50,.48,.74],bell(i,62,.42,.71)],
  [bell(2,0,.54,.88),e('Wind1',0,.96,-1.19,367),bell(0,127,.51,1.32)],
  [e('Lightning1',0,.94,.83,600),bell(2,79,.64,1.04),e('Ice3',50,.61,1.05,470)]);
await foe('MineWarden',(i,p)=>[whoosh(i+6,.91,.74),ring(72,.64,.78*p),earth(i+2,29,.68,1.45)],
  [['metalLatch',0,.79,.69],['creak3',62,.67,.91,315],scrape(3,105,.58,.81)],
  [earth(3,50,.96,.93),ring(76,.69,.75),steel(8,62,.94,.75),whoosh(8,1,.75)]);
await foe('EchoWraith',(i,p)=>[e('Ice'+(i+3),0,.81,1.14*p,379),['Glass_light'+i,8,.43,1.22],['Glass_light'+i,129,.25,.87]],
  [bell(2,0,.58,.8),e('Ice5',0,.78,-1.19,275),bell(2,117,.61,1.2)],
  [e('Ice2',0,.94,.82,670),e('Ice1',116,.61,1.14,520),['Glass_medium3',76,.45,.84]]);
await foe('AbyssMinotaur',(i,p)=>[growl(1,0,.62,.76*p),earth(i+1,29,.92,.83),whoosh(7+i,1,.65)],
  [growl(1,0,1,.64,815),earth(4,158,.62,.77)],
  [earth(3,0,.94,.76),earth(1,132,.72,.96),growl(2,32,.81,.68,614),bite(3,93,1,.79)]);
await foe('GorgonEuryale',(i,p)=>[e('Water'+(i+3),0,.67,.92*p,451),e('Ice3',18,.61,1.29,377),leaf(i,13,.83,.68)],
  [e('Healing2',0,.54,-.74,425),leaf(4,88,.76,.84),bell(2,89,.61,.54)],
  [earth(3,29,.79,1.08),e('Ice1',0,.94,.73,641),leaf(3,27,.56,.67)]);
await fx('GorgonEuryale-summon',[e('Plant4',0,.82,.8,650),e('Water3',120,.64,.78),leaf(2,161,.69,.87)]);
await foe('Cerberus',(i,p)=>[growl(2,0,.79,.91*p),e('Fire'+[3,5][i],0,.88,.92,515),bite(i,76,.83,.91)],
  [growl(2,0,.97,.72,701),growl(1,117,.65,.91,664),e('Fire1',119,.72,.77,674)]);
await fx('Cerberus-lava',[e('Water3',0,.58,.58,711),e('Fire3',0,.89,.54,947),earth(4,119,.63,.74),e('Fire5',245,.62,.81,723)]);
await foe('ChronosTimeWeaver',(i,p)=>[bell(1,0,.83,.68*p),['metalClick',4,.68,.65],e('Lightning'+[2,4][i],0,.84,.84,544,88)],
  [['metalClick',0,.82,.74],['metalClick',156,.61,.62],bell(1,60,.62,.53),e('Wind2',0,.83,-.78,372),e('Lightning1',238,.83,.71,734)]);
// The campaign guardians share some behaviours with the descent but have their own timbres.
await fx('Ett',[earth(3),steel(5,77,.61,.66),bite(2,103,.81,.67)]);
await fx('Ett-phase',[earth(1),steel(3,63,.73,.61),steel(6,178,.61,.83),bone(3,28,.7,.51)]);
await fx('Ile',[bell(1,30,.59,1.05),whoosh(2,.97,1.43),e('Wind5',12,.78,1.62,341,56)]);
await fx('Liara',[e('Ice4',0,.93,1.21,517),bell(2,46,.63,1.26),bell(2,177,.41,1.68)]);
await fx('Liara-phase',[e('Lightning1',0,.68,.83),e('Ice2',31,.82,1.11),bell(3,65,.56,.94),bell(3,164,.42,1.41),bell(3,263,.35,1.88)]);
await fx('Charcoal',[steel(1,73,.74,.71),e('Fire4',0,.96,.86),bone(4,77,.78,.85)]);
await fx('Gorn',[growl(2,0,.81,.72),e('Fire5',0,.99,.86),earth(4,3,.81,.71)]);
await fx('Gorn-phase',[growl(1,0,.82,.75),growl(2,67,.62,.91),growl(2,134,.61,.64),e('Fire1',15,1,.69,715),earth(3,61,.64,.8)]);
await fx('Belfry',[bell(1,5,1,.64),earth(4,16,.91,.86),ring(70,.32,.5)]);
await fx('Belfry-phase',[bell(1,3,.91,.57),bell(4,153,.65,.85),e('Ice5',0,.92,.78),earth(1,10,.88,.93)]);
await fx('Ancient',[e('Wind4',0,.8,.81,658),bell(2,11,.68,.49),e('Lightning2',0,.97,.63,736),growl(1,17,.4,.55)],.13);
await fx('Ancient-phase',[bell(4,0,.87,.61),bell(1,117,.68,.915),bell(3,234,.56,.4575),e('Lightning1',0,.94,.62,842),
  e('Fire4',93,.81,.73),e('Ice1',155,.71,.89),growl(2,48,.43,.68)],.14);


// Short acoustic game cues. Multi-hit embellishments never mask the next command.
await set('step',(i,p)=>[['footstep_grass'+i,0,.60,1.14*p,142,4750],['footstep_concrete'+i,10,.79,.78*p,164,4360],['cloth'+(i+1),0,.23,1.21,132,4200]],4,.014);
await set('stone',(i,p)=>[['footstep_concrete'+i,5,.85,.82*p,128,5180],['footstep0'+(i+2),0,.72,1.27,193,4910]],4,.056);
await set('floorboards',(i,p)=>[['footstep_wood'+i,0,.91,.92*p],['footstep_carpet'+i,0,.52,.86*p],['cloth'+(i+1),0,.26,1.51,153,4100]],4,.024);
await set('hooves',(i,p)=>[['Wood_medium'+i,0,.71,.86*p],bone(i+1,60,.77,1.05),['footstep_grass'+i,2,.61,.77]],3,.027);
await set('page',(i,p)=>[['bookFlip'+(i+1),0,.93,1.18*p,316,4900],['footstep_carpet'+i,8,.35,1.28]],3,.022);
await set('ui',(i,p)=>[bone(i,0,.79,1.68*p),['cloth'+(i+1),0,.39,1.72,91,3800],['Glass_light3',1,.21,1.08*p,122,2800]],3,.021);
await fx('pouch',[['clothBelt2',0,.82,1.16,289],['beltHandle2',47,.41,.83,184],['dropLeather',69,.6,1.16,294]]);
await fx('equip',[['clothBelt',0,.81,.94,290],['metalLatch',87,.7,1.22,213],steel(3,142,.31,.8)]);
await fx('heal',[e('Water1',0,.61,1.5,340),bell(0,0,.61,1.26),bell(0,96,.49,1.68)],.069);
await fx('level',[bell(1,0,.74,1),bell(1,96,.67,1.26),bell(1,192,.65,1.499),bell(1,291,.56,2),e('Wind5',12,.42,1.6,396),ring(284,.21,1.09)],.086);
await set('gold',(i,p)=>[['handleCoins',0,.81,p*1.22,225,6580,102],bell(2,3,.46,1.498),bell(2,74,.56,2),['Glass_light1',78,.27,1.24,182]],2,.057);
await fx('trade',[['handleCoins2',0,.91,.91,315],['dropLeather',41,.66,1.36,220],bell(0,34,.43,1.26),bell(0,132,.48,1.499)]);
await fx('chest',[['metalLatch',0,.69,.79],['creak3',74,.62,1.47,364],bone(1,163,.67,.91),['handleCoins2',221,.75,1.33,435],bell(0,230,.38,1.499),bell(0,312,.42,2)]);
await fx('gate',[['metalLatch',0,.83,.72],['doorOpen_2',32,.84,1.18,769,4800],['creak2',93,.56,.81,598,3500],
    earth(2,91,.59,.63),['Plank_medium3',497,.85,.63,371],steel(1,495,.34,.47)],.096);
await fx('threshold',[['doorOpen_1',0,.97,1.14,520,4680],['creak1',19,.68,1.26,380,3200],['doorClose_3',344,.59,1.29,324,3630]]);
await fx('transition',[whoosh(11,.57,.45),e('Wind4',0,.69,.81,625,234,2900),['cloth3',120,.61,.68,322],bone(0,259,.38,.72)]);
await fx('wood',[['Plank_medium2',0,1,.83,280],['dropLeather',2,.51,1.07,233]]);
await fx('intent',[['metalLatch',1,.48,.92,135,3650],bone(1,0,.53,.85),bell(3,1,.56,.85),bell(3,81,.36,.71)],.034);
await fx('valve',[['metalClick',2,1,.69,276],['creak1',20,.68,.76,317,3800],['metalLatch',185,.63,.77,203],bone(0,207,.69,.83)]);
for(let i=0;i<3;i++)await fx('forge-'+(i+1),[steel([4,1,6][i],0,.89,.73),bone(i,7,1,.61),ring(5,.64,[.74,.932,1.11][i]),bell(2,17,.47,[.89,1.122,1.335][i])]);
await fx('resonance',[bell(3,3,.7,.88),bell(2,106,.61,1.32),bell(3,217,.57,1.76),e('Water5',25,.44,1.35,450,148,3400)],.097);
await fx('burn',[e('Fire4',0,.78,1.43,253,38),leaf(2,2,.47,1.45)]);
await fx('death',[e('Earth4',0,.79,.66,660,90),['dropLeather',115,.78,.62,596],bell(2,194,.58,.67),bell(2,455,.46,.5)],.12);
await fx('victory',[bell(1,0,.81,1),bell(1,104,.67,1.26),bell(1,210,.67,1.499),bell(1,318,.66,2),
  bell(1,500,.52,1.499),bell(1,650,.63,2),['handleCoins',282,.57,1.14,382],e('Wind1',13,.34,.89,966,294)],.131);

// The watch signal in the journal: three short strikes, a silence, two replies.
// Layer the resonant body, a quieter rim and the returning sound of the shaft.
const call=[];
for(const [i,t] of [0,326,646,1550,1925].entries()){
  const tone=i<3?.67:.5, v=[.96,.81,.9,.95,1][i];
  call.push(['chime3',t,v*.78,tone,1640,4650,0,2],
            ['chime1',t+4,v*.44,tone*1.98,1560,5060,0,3],
            ['Mining2',t+3,v*.23,tone*1.17,980,4150,0,3],
            ['chime2',t+7,v*.38,tone*1.52,1330,3090,0,3],
            ['chime4',t+10,v*.57,tone*.59,2040,2460,0,3],
            ['chime3',t+149,v*.21,tone*.995,1250,1600,0,14]);
}
await fx('watch-call',call,.121);

decoder.free();
const cues=process.argv.slice(2);
if(cues.length){
  audition(cues.map(k=>mixes.get(k)??(()=>{throw Error('Unknown '+k)})()));
} else {
  const stats=Array.from(mixes,([name,data])=>({name,seconds:data.length/hz,...metrics(data)}));
  for (const prop of ['peak','attack','rms']){
    const values=stats.map(a=>20*Math.log10(a[prop]));
    console.log(prop,Math.min(...values).toFixed(2),Math.max(...values).toFixed(2),'dB');
  }
  fs.writeFileSync(source+'/levels.json',JSON.stringify(stats,null,2));
  fs.mkdirSync(bank,{recursive:true});
  for(const [name,pcm] of mixes)save(path.join(bank,name+'.wav'),pcm);
}
console.log(mixes.size+' WAV, '+library.size+' original recordings');
}

