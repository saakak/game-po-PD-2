// Offline production. Sources, names, licenses and invocation in ASSETS.md.
// Use an equal-power overlap inside a recording, then encode one seamless loop.
// All WAV/OGG content is ready before the WPF game starts.
import fs from 'node:fs';
import {spawnSync} from 'node:child_process';
const hz=44100;
const source='artifacts/foley/fields', dest='Assets/Audio/Ambience';
const ff=process.env.FFMPEG || 'artifacts/foley/node_modules/@ffmpeg-installer/win32-x64/ffmpeg.exe';
const raw=['-ar','44100','-ac','2','-f','f32le'];
fs.mkdirSync(dest,{recursive:true});
function convert(args,input){
    const r=spawnSync(ff,['-loglevel','error','-y',...args],{input,maxBuffer:80e6,windowsHide:true});
    if(r.error || r.status)throw r.error||Error(r.stderr.toString());
    return new Float32Array(r.stdout.buffer,r.stdout.byteOffset,r.stdout.byteLength/4);
}
function power(data){
    let squares=0,peak=0;
    for(const s of data){squares+=s*s;peak=Math.max(peak,Math.abs(s));}
    return {rms:Math.sqrt(squares/data.length),peak};
}
const rate=seconds=>Math.round(seconds*hz)*2;
function bed(key,length,layers,attenuate=1){
    if(process.argv.length>2 && !process.argv.slice(2).includes(key))return;
    const overlap=rate(1.7);
    const out=new Float32Array(rate(length));
    for(const [file,start,volume,lo,hi,speed=1] of layers){
        const filter='aresample=44100,asetrate='+Math.round(speed*hz)+',aresample=44100,highpass=f='+lo+',lowpass=f='+hi;
        const data=convert(['-ss',String(start),'-i',source+'/'+file,'-af',filter,'-t',String(length+1.75),...raw,'pipe:1']);
        if(data.length<out.length+overlap)throw Error('Insufficient length '+file+' '+data.length/88200);
        const scale=volume/power(data).rms;
        for(let i=0;i<out.length;i++){
            // Keep the first sample after the seam adjacent to the last head sample.
            let v=data[i+overlap],n=i+overlap-out.length;
            if(n>=0){
                let t=Math.floor(n/2)*Math.PI/(overlap-2);
                v=v*Math.cos(t)+data[n]*Math.sin(t);
            }
            out[i]+=v*scale;
        }
    }
    const gain=.063*attenuate/power(out).rms;
    for(let i=0;i<out.length;i++)out[i]=.53*Math.tanh(gain*out[i]/.53);
    // Put the codec boundary in a quiet 12 ms window at a stereo zero crossing.
    let seam=0,best=Infinity;
    for(let i=rate(.02);i<rate(1.7);i+=2){
        let cost=Math.abs(out[i])+Math.abs(out[i+1])+Math.abs(out[i-2])+Math.abs(out[i-1]);
        if(cost>=best)continue;
        for(let j=i-530;j<i+530;j+=10)cost+=out[j]**2+out[j+1]**2;
        if(cost<best){best=cost;seam=i;}
    }
    const natural=new Float32Array(out.length);
    natural.set(out.subarray(seam));
    natural.set(out.subarray(0,seam),out.length-seam);
    const path=dest+'/'+key+'.ogg';
    convert([...raw,'-i','pipe:0','-c:a','libvorbis','-q:a','4',path],Buffer.from(natural.buffer));
    const actual=convert(['-i',path,...raw,'pipe:1']);
    const {rms,peak}=power(actual);
    const edge=Math.max(Math.abs(actual[0]-actual[actual.length-2]),Math.abs(actual[1]-actual[actual.length-1]));
    if(!Number.isFinite(peak)||peak>.72||rms<.02||edge>.047)throw Error(key+' '+JSON.stringify({peak,rms,edge}));
    console.log(key,Math.round(actual.length/(2*hz))+'s',...['rms','peak','edge'].map((k,i)=>k+' '+(20*Math.log10([rms,peak,edge][i])).toFixed(1)+' dB'));
}
bed('grove',38,[['forest.mp3',1,.84,190,6450],['sky.wav',2,.52,116,2800,.96]]);
bed('night',33,[['sky.wav',3,.8,110,3100,.9],['crickets.mp3',1,.58,630,6100,.93]]);
bed('surf',61,[['river.mp3',156,1,85,4200,.81],['sky.wav',2,.30,180,3600,.64]]);
bed('river',43,[['river.mp3',9,1,145,5550,.95]]);
bed('hearth',26,[['hearth.wav',.5,1,80,4400,.97]]);
bed('furnace',34,[['hearth.wav',.1,.82,80,4100,.77],['sky.wav',2,.55,87,1350,.72]]);
bed('crypt',63,[['dungeon.ogg',2,1,90,5400],['sky.wav',0,.41,107,2050,.59]]);
bed('shaft',45,[['dungeon.ogg',22,.8,130,6500,1.22],['river.mp3',52,.34,230,1880,.66],['sky.wav',1,.67,122,2800,.85]]);
bed('heights',37,[['sky.wav',4,1,132,4000,.89],['wind.ogg',39,.33,425,5860,.85]]);

