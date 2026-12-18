using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private readonly DrawingGroup example = new();
    private OracleSpell previewSpell;
    private long exampleStart;
    private int soundIndex;
    private (int At, string Key)[] exampleSounds = [];
    private int previewBearStage;
    private Control? returnFromExample;

    private static string SpellEffect(OracleSpell spell) => spell switch
    {
        OracleSpell.QQQ_FrostTouch => "На три секунды твои обычные атаки ненадолго замораживают цель.",
        OracleSpell.WWW_VoidSphere => "Стягивает врагов к выбранной клетке. Урон растёт вместе с запасом маны.",
        OracleSpell.EEE_AbyssGaze => "Луч поражает всех врагов на одной линии длиной до шести клеток.",
        OracleSpell.QQW_ShadowShroud => "Повышает уклонение и восстановление здоровья, но замедляет движение.",
        OracleSpell.WEE_HeavenlyWrath => "Метеорит отнимает часть текущего здоровья у одной цели.",
        OracleSpell.QWE_TitanEye => "Замедляет противников в рунном круге. Их атаки восстанавливают здоровье Оракула.",
        OracleSpell.QQE_MoltenArmor => "Доспех блокирует удары и возвращает противнику часть урона огнём.",
        OracleSpell.QWW_PhantomDouble => "Создаёт временную копию Оракула. Рядом нужна свободная клетка.",
        OracleSpell.WWE_StormSurge => "Отбрасывает врагов от центра бури и мешает им применять навыки.",
        _ => "Открывает огненный разлом, который замедляет и обжигает врагов."
    };

    private void OpenSkillPreview(HeroClass heroClass,string key,string name,string description) =>
        StartExample(heroClass,key,name,description,null);

    private void StartExample(HeroClass heroClass,string key,string name,string description,OracleSpell? spell)
    {
        previewHeroClass=heroClass;
        previewSkillKey=key;
        var active=currentScreen is GameScreenState.Battle or GameScreenState.SkillPopup ? runManager.Hero : null;
        previewBearStage=(active as DruidHero)?.Bear.VisualStage ?? 1;
        previewSpell=spell ?? (active as AbyssOracleHero)?.GetCurrentSpell() ?? OracleSpell.QWE_TitanEye;
        if(key=="CAST")
        {
            name=GetOracleSpellName(previewSpell);
            description=previewSpell.ToString()[..3]+"  →  R     "+SpellEffect(previewSpell);
        }
        exampleSounds=(heroClass,key) switch
        {
            (HeroClass.Swordsman,"Q") => [(284,"sword"),(345,"impact"),(586,"critical"),(646,"impact")],
            (HeroClass.Swordsman,"W") => [(125,"guard"),(563,"shield")],
            (HeroClass.Swordsman,"E") => [(88,"dragon"),(503,"dragon-breath"),(812,"burn")],
            (HeroClass.Druid,"Q") => [(255,"teleport")],
            (HeroClass.Druid,"W") => [(231,"roar")],
            (HeroClass.Druid,"E") => [(255,"bear-return")],
            (HeroClass.Druid,"R") => [(190,"bear-command"),(812,previewBearStage>=3?"maul":"claw")],
            (HeroClass.AbyssOracle,"CAST") => [(366,previewSpell.ToString())],
            (_, "Q") => [(250,"frost")],
            (_, "W") => [(250,"lightning")],
            _ => [(250,"fire")]
        };
        returnFromExample=System.Windows.Input.Keyboard.FocusedElement as Control;
        PreviewBadge.Source=SkillIcon(heroClass,key);
        SkillPreviewTitleText.Text=$"{(key=="CAST"?"R":key)}    {name}";
        SkillPreviewDescriptionText.Text=description;
        PracticeScene.Source??=new DrawingImage(example);
        SkillPreviewOverlay.Visibility=Visibility.Visible;
        RestartExample_Click(this,new RoutedEventArgs());
        ReplayExample.Focus();
    }

    private void RestartExample_Click(object sender,RoutedEventArgs e)
    {
        soundIndex=0;
        exampleStart=System.Diagnostics.Stopwatch.GetTimestamp();
        previewPhase=0;
        RenderSkillPreview();
    }

    private void CloseSkillPreview_Click(object sender,RoutedEventArgs e)
    {
        lastAnimationFrame=System.Diagnostics.Stopwatch.GetTimestamp();
        SkillPreviewOverlay.Visibility=Visibility.Collapsed;
        if(returnFromExample is {IsVisible:true})returnFromExample.Focus();
        else if(currentScreen==GameScreenState.Battle)BattleCanvas.Focus();
        returnFromExample=null;
    }

    private void AdvanceExample()
    {
        long elapsed=(long)System.Diagnostics.Stopwatch.GetElapsedTime(exampleStart).TotalMilliseconds;
        previewPhase=(elapsed%1850)/1850d;
        // Repeat the movement silently until the player explicitly asks to hear it again.
        while(soundIndex<exampleSounds.Length && elapsed>=exampleSounds[soundIndex].At)
        {
            var cue=exampleSounds[soundIndex++];
            if(elapsed-cue.At<160)gameAudio.PlayCue(cue.Key);
        }
        RenderSkillPreview();
    }

    private void RenderSkillPreview()
    {
        if(!SkillPreviewOverlay.IsVisible)return;
        using var dc=example.Open();
        var area=new Rect(0,0,720,288);
        dc.PushClip(new RectangleGeometry(area));
        dc.DrawImage(Art("preview-bay",240,96,a=>a.PracticeBay()),area);
        int ms=(int)(previewPhase*1850);
        double Time(int start,int length)=>Math.Clamp((ms-start)/(double)length,0,1);
        double Arc(int start,int length)=>Math.Sin(Time(start,length)*Math.PI);
        string key=previewSkillKey;
        const double floor=201;
        void Draw(string sprite,double x,double feet,int frame=0,double opacity=1,double scale=3,bool faceLeft=false)
        {
            if(opacity<=0)return;
            var bitmap=renderer.ExampleSprite(sprite,frame);
            double width=bitmap.PixelWidth*scale, height=bitmap.PixelHeight*scale;
            dc.PushOpacity(Math.Min(1,opacity));
            if(faceLeft)dc.PushTransform(new ScaleTransform(-1,1,x,0));
            dc.DrawImage(bitmap,new Rect(Math.Round(x-width/2),Math.Round(feet-height),width,height));
            if(faceLeft)dc.Pop();
            dc.Pop();
        }
        void Actor(string id,double x,int frame=0,double opacity=1,double hop=0,bool left=false)
        {
            dc.DrawEllipse(Ink("#750B0C1D"),null,new Point(x,floor-3),34,8);
            if(id is "party-0" or "party-1" or "party-2")
            {
                string role=id=="party-0"?"Мечник":id=="party-1"?"Друид":"Оракул";
                var (act,at)=id switch
                {
                    "party-0"=>key switch
                    {
                        "Q"=>(HeroAct.Slash,ms<482?345:646),
                        "W"=>(HeroAct.Guard,563),
                        _=>ms<418?(HeroAct.Dragon,222):(HeroAct.Breath,560)
                    },
                    "party-1"=>key switch
                    {
                        "Q"=>(HeroAct.Call,432),"W"=>(HeroAct.Roar,465),
                        "E"=>(HeroAct.Rise,411),_=>(HeroAct.Rush,300)
                    },
                    _=>key switch
                    {
                        "CAST"=>(HeroAct.Spell,395),"Q"=>(HeroAct.Frost,265),
                        "W"=>(HeroAct.Volt,265),_=>(HeroAct.Fire,265)
                    }
                };
                int wind=act==HeroAct.Guard?407:act==HeroAct.Slash?137:188;
                int recover=act==HeroAct.Guard?449:act==HeroAct.Slash?144:313;
                int phase=TurnMotion.Frame(ms-at+wind,wind,recover);
                if(ms<at-wind || ms>at+recover || id=="party-2" && x>310)
                {act=HeroAct.Rest;phase=IdleFrame(ms*.001);}
                var sprite=VelisArt.Fighter(role,0,act,phase,left,id=="party-0" && key=="E" && ms is >223 and <1560);
                if(opacity<1)dc.PushOpacity(opacity);
                const double k=3.8;
                dc.DrawImage(sprite,new Rect(x-VelisArt.FootX*k,floor-hop-VelisArt.FootY*k,VelisArt.PoseWidth*k,VelisArt.PoseHeight*k));
                if(opacity<1)dc.Pop();
            }
            else Draw(id,x,floor-hop,frame,opacity,3.8,left);
        }
        void Ripple(double x,string color,int start,int length,double distance=100)
        {
            double t=Time(start,length);
            if(t is <=0 or >=1)return;
            dc.PushOpacity(1-t);
            double radius=23+distance*Math.Sqrt(t);
            dc.DrawEllipse(null,new Pen(Ink(color),5-t*3),new Point(x,floor-10),radius,radius*.42);
            for(int i=0;i<9;i++)
            {
                double a=(i*2*Math.PI/9)+.25;
                dc.DrawRectangle(Ink(color),null,new Rect(Math.Round(x+radius*Math.Cos(a)),Math.Round(floor-20+radius*.38*Math.Sin(a)-t*33),5,5));
            }
            dc.Pop();
        }
        void Bolt(double x1,double x2,int start,int length,string color,double y1=153,double y2=153)
        {
            if(ms<start || ms>start+length)return;
            double t=Time(start,length);
            for(int i=3;i>=0;i--)
            {
                double u=Math.Max(0,t-i*.028),x=x1+(x2-x1)*u,y=y1+(y2-y1)*u-28*Math.Sin(Math.PI*u);
                int r=12-2*i;
                dc.DrawEllipse(Ink(color),null,new Point(x,y),r,r);
                if(i==0)dc.DrawEllipse(Ink("#FFF2BE"),null,new Point(x-2,y-2),5,5);
            }
        }
        foreach(double x in new[]{33d,684})Draw("torch-"+ms/116%3,x,119);
        string enemy=$"foe-{(int)EnemyType.GraveWalker}";
        if(previewHeroClass==HeroClass.Swordsman)
        {
            if(key=="Q")
            {
                double hit=Arc(310,180)+Arc(606,192);
                Actor("party-0",266+24*hit);
                Actor(enemy,394+21*hit,0,1,7*hit,true);
                foreach(int onset in new[]{300,600})
                {
                    if(ms>=onset && ms<onset+185)
                    {
                        new MotionInk(dc,3.8).Sweep(new Point(295,163),new Vector(1,0),
                            Time(onset,185),MotionInk.Gold,21,onset==600);
                    }
                    Ripple(394,"#FFAF55",onset+43,330,52);
                }
                Caption(dc,"Мало здоровья",new Point(266,234));
                Caption(dc,"Двойной удар",new Point(434,234));
            }
            else if(key=="W")
            {
                Actor("party-0",236);
                Actor(enemy,428-94*Arc(340,453),ms is >=365 and <=598?4:0,1,0,true);
                if(ms is >125 and <1320)
                {
                    dc.DrawEllipse(Ink("#2457CFFC"),new Pen(Ink("#9BDBFF"),4),new Point(236,156),59,62);
                    dc.DrawImage(PreviewBadge.Source,new Rect(261,132,54,54));
                }
                Ripple(298,"#A3F4FC",560,418,63);
                Caption(dc,"Щит",new Point(236,234));
                Caption(dc,ms<560?"Замах":"Удар заблокирован",new Point(443,234));
            }
            else
            {
                Actor("party-0",172);
                Actor(enemy,485,0,1,9*Arc(796,340),true);
                Actor(enemy,560,0,1,7*Arc(845,340),true);
                Ripple(172,"#FFC081",92,550);
                Bolt(196,490,491,319,"#FF732D");
                for(int i=0;i<3;i++)Ripple(506,"#FF9546",781+91*i,560,109);
                Caption(dc,"Дракон",new Point(172,234));
                Caption(dc,"Урон по площади",new Point(517,234));
            }
        }
        else if(previewHeroClass==HeroClass.Druid)
        {
            Actor("party-1",164);
            double x=key switch
            {
                "Q"=>ms<451?506:276,
                "R"=>286+149*Time(290,512),
                "W"=>388,
                _=>295
            };
            double opacity=key=="Q"?1-Arc(225,450):key=="E"?Time(298,463):1;
            int paw=key switch
            {
                "R" when ms is >690 and <1090=>ms<812?3:4,
                "R" when ms is >290 and <=690=>1+ms/122%2,
                "W" when ms is >211 and <810=>ms<472?3:4,
                "E" when ms is >311 and <706=>3,_=>0
            };
            Actor("companion-"+previewBearStage,x,paw,opacity,
                key=="R"?20*Arc(290,515):key=="E"?14*Arc(323,546):0);
            if(key is "W" or "R") Actor(enemy,563+(key=="W"?61*Time(495,663):12*Arc(828,210)),0,1,0,true);
            if(key=="Q"){Ripple(506,"#9EE6AE",221,421);Ripple(276,"#A0F2CB",440,463);}
            if(key=="E"){Ripple(295,"#7BFCCA",249,606);Ripple(295,"#FFDD90",427,570,64);}
            if(key=="R")
            {
                Ripple(518,"#FFBD68",801,337,62);
                new MotionInk(dc,3.8).Rake(new Point(505,159),new Vector(1,0),Time(758,212),MotionInk.Gold);
            }
            if(key=="W")foreach(double at in new[]{164d,388})foreach(int onset in new[]{222,467})
                Ripple(at,"#F7D477",onset,596,151);
            Caption(dc,"Друид",new Point(164,234));
            Caption(dc,key switch{"W"=>"Страх","Q"=>"К хозяину","R"=>"Наступление",_=>"Снова в бою"},new Point(key=="W"?565:Math.Max(x,325),234));
        }
        else
        {
            double push=Time(430,373)*(previewSpell==OracleSpell.WWW_VoidSphere?-108:previewSpell==OracleSpell.WWE_StormSurge?85:0);
            Actor("party-2",200);
            if(key!="CAST")
            {
                string color=key=="Q"?"#80EBFF":key=="W"?"#DBB2FF":"#FF823D";
                double angle=previewPhase*Math.Tau;
                Bolt(200+Math.Cos(angle)*75,200+Math.Cos(angle)*75,0,1850,color,115+Math.Sin(angle)*24,115+Math.Sin(angle)*24);
                Draw("party-2",485,floor,0,.62,3.8);
                for(int i=0;i<3;i++)
                    dc.DrawEllipse(Ink(i==2?color:"#57718A"),new Pen(Ink("#FFF3CC"),1),new Point(445+40*i,74),13,13);
                Caption(dc,$"Сфера {key}",new Point(200,234));
                Caption(dc,"Три сферы   →   R",new Point(485,234));
            }
            else
            {
                bool ally=previewSpell is OracleSpell.QQQ_FrostTouch or OracleSpell.QQW_ShadowShroud or OracleSpell.QQE_MoltenArmor;
                bool copy=previewSpell==OracleSpell.QWW_PhantomDouble;
                bool storm=previewSpell==OracleSpell.WWE_StormSurge;
                double focus=ally || storm?200:copy?333:previewSpell==OracleSpell.EEE_AbyssGaze?610:489;
                if(copy)Actor("party-2",333,0,Time(371,321)*.67);
                Actor(enemy,522+push,0,1,0,true);
                SpellMotion.Draw(dc,previewSpell,new Point(200,floor),new Point(focus,floor),
                    3.8,Time(215,873));
                Caption(dc,previewSpell.ToString()[..3]+"   →   R",new Point(200,234));
                Caption(dc,copy?"Двойник":ally?"Эффект на герое":"Цель",new Point(502,234));
            }
        }
        dc.Pop();
    }
}
