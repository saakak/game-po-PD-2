# Offline only. Original PCM effects, valley ambience and the Velis score.
param([switch]$ThemesOnly)
$ErrorActionPreference='Stop'
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Linq;
using static System.Math;
public static class Soundscape {
  const int Rate=32000;
  const double Tau=2*PI;
  static string root;
  static Random dice=new Random(731);
  static double Noise()=>dice.NextDouble()*2-1;
  static double Note(double t,double f,double fall,double rise=.002) =>
      t<0?0:Sin(Tau*t*f)*Exp(-t*fall)*(1-Exp(-t/rise));
  static double Tap(double t,double f) => t<0 ? 0 :
      Note(t,f,33) + .43*Note(t,1.52*f,48)+.22*Note(t,3.8*f,77)+
      .24*Noise()*Exp(-90*t);
  static double Tine(double t,double f) => Note(t,f,7)+.40*Note(t,f*2.013,11)+.16*Note(t,f*3.93,16)+.10*Note(t,5.1*f,27);
  static void Clip(string key,double seconds,double db,Func<double,double> sound,bool loop=false){
    var samples=new double[(int)(Rate*seconds)];
    for(int i=0;i<samples.Length;i++){
      double t=(double)i/Rate;
      samples[i]=sound(t)*(loop ? 1:Min(1,t*900)*Min(1,(seconds-t)*48));
    }
    double rms=Sqrt(samples.Average(v=>v*v)),peak=samples.Max(v=>Abs(v));
    double gain=Min(.66/peak,Pow(10,db/20)/rms);
    using(var file=new BinaryWriter(File.Create(Path.Combine(root,key+".wav")))){
      file.Write(0x46464952);file.Write(36+samples.Length*2);file.Write(0x45564157);
      file.Write(0x20746d66);file.Write(16);file.Write((short)1);file.Write((short)1);
      file.Write(Rate);file.Write(Rate*2);file.Write((short)2);file.Write((short)16);
      file.Write(0x61746164);file.Write(2*samples.Length);
      foreach(double x in samples) file.Write((short)Round(x*gain*32767));
    }
    Console.WriteLine("{0}    RMS {1:F1}    peak {2:F1} dBFS",key,20*Log10(rms*gain),20*Log10(peak*gain));
  }
  static double Bird(double t,double f,double len){
    if(t<0 || t>=len)return 0;
    double p=t/len;
    return Sin(Tau*t*(f+380*Sin(PI*p*.9)))*Pow(Sin(PI*p),2);
  }
  static double Bell(double t,double f) => t<0 ? 0 :
       Note(t,f*.5,1.35,.028)*.35+Note(t,f,1.45,.012)+Note(t,f*1.004,1.58,.015)*.32+
       Note(t,f*2.005,2.1,.008)*.32+Note(t,f*2.718,3.8,.008)*.13+Note(t,f*4.063,4.2,.006)*.09;
  static double Code(double t){
    double v=0;
    for(int i=0;i<5;i++){
      var at=t-(i<3?.265*i:1.24+.32*(i-3));
      var f=i<3?293.66:220;
      v+=.68*Bell(at,f)+.27*Bell(at-.134,f)+.16*Bell(at-.21,f)+.36*Note(at,f*.71,24);
    }
    return v;
  }
  static void Score(){
    Clip("watch-call",3.9,-22.7,Code);
    // Sixteen bars at 80 bpm. Wrap the release of each note, including the
    // echo taps, onto the first bar so the repeats have no abrupt cutoff.
    const int duration=48;
    var dry=new double[duration*Rate];
    Action<double,double,int,double,int> voice=(start,len,midi,volume,timbre)=>{
       double f=440*Pow(2,(midi-69)/12d);
       int offset=(int)Round(start*Rate);
       for(int i=0;i<(int)(Rate*len);i++){
          double t=(double)i/Rate,p=Tau*t*f,e=Min(1,(len-t)*5);
          double s=0;
          switch(timbre){
             case 0: // muted harp
               s=Note(t,f,2.78,.008)+.43*Note(t,2.004*f,4.1,.007)+.15*Note(t,f*3,5.6,.005);
               break;
             case 1: // quiet bow
               s=Pow(Sin(PI*t/len),1.25)*(.6*Sin(p)+.35*Sin(1.002*p)+.12*Sin(2*p));
               break;
             case 2: // recorder
               p+=.112*Sin(Tau*4.7*t)*(1-Exp(-t*3));
               s=Min(1,t*7)*Min(1,(len-t)*4)*(.75+.2*Sin(PI*t/len))*(Sin(p)+.19*Sin(2*p)+.056*Sin(3*p));
               break;
             default:s=Bell(t,f);break;
          }
          dry[(offset+i)%dry.Length]+=volume*e*s;
       }
    };
    int[][] harmony={
        new[]{40,47,55,59}, new[]{36,43,52,59}, new[]{43,50,59,62}, new[]{38,45,54,64},
        new[]{33,40,52,60}, new[]{36,43,52,55}, new[]{40,47,55,59}, new[]{35,42,51,57},
        new[]{36,43,52,59}, new[]{38,45,54,57}, new[]{40,47,55,62}, new[]{43,50,59,62},
        new[]{33,40,52,60}, new[]{40,47,55,59}, new[]{36,43,52,59}, new[]{38,45,54,57}
    };
    int[] pattern={0,1,2,3,1,2,3,2};
    for(int b=0;b<16;b++){
       double start=3*b;
       int[] c=harmony[b];
       voice(start,3.42,c[0],.23,1);
       voice(start+.25,2.82,c[2],.085,1);
       for(int j=0;j<8;j++){
          if((j==3 || j==6) && b%2==0 || b%4==3 && j>=6) continue;
          double gain=(j==0?.33:j==4?.24:.165)*(b%4==0?.85:1);
          voice(start+j*.375+.008*(j%3),2.1,c[pattern[j]]+(j==6?12:0),gain,0);
       }
    }
    // Three calls from the square followed by two lower answers.
    for(int i=0;i<5;i++){
        voice(i<3?.45+i*.375:1.95+(i-3)*.51,3.6,i<3?62:57,.22,3);
        voice(i<3?24.45+i*.375:25.95+(i-3)*.51,3.6,i<3?74:69,.115,3);
    }
    int[,] tune={
      {8,4,71},{13,2,69},{15,3,67},{19,3,64},{23,4,66},{27,2,69},{30,3,67},
      {35,2,64},{38,3,67},{42,3,72},{46,2,71},{48,4,67},{54,2,64},{56,5,63},
      {72,3,66},{75,2,69},{78,3,71},{82,2,67},{85,2,64},{88,6,62},
      {96,3,64},{100,3,69},{104,2,67},{107,2,66},{110,4,64},{116,2,67},{118,2,64},{120,4,62}
    };
    for(int i=0;i<tune.GetLength(0);i++) voice(tune[i,0]*.375,.375*tune[i,1],tune[i,2],.142,2);
    var wet=(double[])dry.Clone();
    int[] delays={1047,2431,3623,6151,8971,12511,18097,24239};
    for(int d=0;d<delays.Length;d++)
    for(int i=0;i<dry.Length;i++)
        wet[(i+delays[d])%wet.Length]+=dry[i]*(.155-.015*d);
    Clip("velis-theme",duration,-23,t=>wet[(int)Round(t*Rate)],true);
  }
  public static void Render(string path,bool themesOnly){
    root=path;
    Score();
    if(themesOnly) return;
    int i=0;
    foreach(double pitch in new[]{392.0,493.88,587.33})
        Clip("forge-"+(++i),.59,-21.5,t=>Tap(t,178)+.58*Tine(t,pitch)+
          .28*Note(t,pitch*2.78,15)+.15*Note(t,pitch*4.32,21)+.13*Tine(t-.043,pitch));
    Clip("wood",.21,-23,t=>Tap(t,206)+.3*Tap(t-.025,313));
    Clip("page",.20,-25,t=>.5*Tap(t,334)+.55*Note(t-.02,523.25,22)+.09*Noise()*Exp(-20*t));
    Clip("threshold",.62,-23,t=>.7*Tap(t,145)+.28*Tap(t-.092,205)+.51*Tine(t-.05,587.33)+.3*Tine(t-.124,880));
    Clip("resonance",.89,-22,t=>Tine(t,440)+.67*Tine(t-.12,659.25)+.58*Tine(t-.24,880));
    double v=0;
    Clip("valve",.5,-23,t=>.68*Tap(t,128)+.4*Tap(t-.093,264)+
       .7*(v+=.19*(Noise()-v))*Exp(-6*t)*Min(t*14,1));
    Clip("intent",.36,-23,t=>.63*Tap(t,114)+Note(t,196,13)+.36*Note(t-.075,233,17));
    double low=0,mid=0;
    Clip("brook",19,-27,t=>{
        double r=Noise();low+=.015*(r-low);mid+=.095*(r-mid);
        double stream=(.37*low+.06*mid+.012*r)*(.86+.1*Sin(t*Tau/19)+.05*Sin(t*5*Tau/19));
        double call=Bird(t-1.6,1680,.19)+.8*Bird(t-1.89,1530,.12)+.7*Bird(t-2.1,1760,.13)
           +.48*Bird(t-7.7,1480,.14)+.51*Bird(t-8.12,1540,.16)+.6*Bird(t-14.4,1240,.24);
        return stream+.043*call;
    });
  }
}
'@
[Soundscape]::Render((Resolve-Path (Join-Path $PSScriptRoot '../Assets/Audio')).Path,[bool]$ThemesOnly)
