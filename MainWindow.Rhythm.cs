using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private ForgeBeat? rhythm;
    private double rhythmStart;
    private Border? hammer, targetZone, strikeCentre;
    private readonly List<TextBlock> forgePhases=new();
    private TextBlock? strikeVerb;
    private TextBlock? rhythmStatus;
    private double rhythmElapsed;
    private bool slowHammer;
    private const double BarLength=480;

    private sealed record SmithJob(string Design,string Label,string Costs,Action<Metalwork> Complete,Action Return,bool Tempering=false);
    private SmithJob? activeJob;
    private Image? workScene;
    private double lastStrike;
    private int displayedStrike;
    private bool? readyToStrike;
    private ImageSource ToolArt(string id)=>Art($"icon/{story.Name}/{id}",56,56,
        a=>a.ToolIcon(id=="leta"?"Мечник":story.Name,id));

    private Image PixelScene(ImageSource image,int width,int height)
    {
        var sceneImage=new Image {Source=image,Width=width,Height=height,Stretch=Stretch.Fill,
            HorizontalAlignment=HorizontalAlignment.Center,SnapsToDevicePixels=true};
        RenderOptions.SetBitmapScalingMode(sceneImage,BitmapScalingMode.NearestNeighbor);
        var scale=new Viewbox {Child=sceneImage,StretchDirection=StretchDirection.DownOnly,
            HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,4,7,5)};
        Options.Children.Add(scale);
        return sceneImage;
    }

    private void ShowPiece(string id)
    {
        string role=id=="leta"?"Мечник":story.Name;
        PixelScene(Art($"blade/{role}/{id}",196,46,a=>a.ForgePlaque(role,id)),588,138);
    }

    private ImageSource Anvil(string id,int stage,int frame,int hit)
    {
        string role=id=="leta"?"Мечник":story.Name;
        return Art($"anvil/{role}/{id}/{stage}/{frame}/{hit}",216,64,
            a=>a.SmithStation(role,id,stage,frame,hit));
    }

    private void EndBeat()
    {
        rhythm=null;hammer=targetZone=strikeCentre=null;rhythmStatus=strikeVerb=null;
        forgePhases.Clear();
        activeJob=null;workScene=null;
    }

    private void BeginRhythm(bool slow)
    {
        if(story.Get("Заготовка Леты")!=1 || !story.Smith || story.OrderBlade!=null)return;
        ForgeRound(new SmithJob("leta",Chronicle.Commission,"Заготовка Леты   ·   Награда за ручную работу — уголь",
            rewarded=>{
                if(!story.ForgeOrder()){ Workshop("Заказ уже закрыт или нет заготовки.");return; }
                if(rewarded!=Metalwork.Standard)story.Add("Уголь");
                Workshop((rewarded!=Metalwork.Standard?"Торн подарил уголь (+1). ":"")+"Клинок готов. Отнеси заказ в архив Леты.","leta");
            },()=>Workshop()),slow);
    }

    private void ForgeRound(SmithJob job,bool slow=false)
    {
        Sheet("Ритм кузницы   ·   "+job.Label);
        slowHammer=slow;
        activeJob=job;
        rhythm=new ForgeBeat(slow,job.Design,job.Tempering);
        var progress=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(0,0,7,3)};
        foreach(string step in ForgeSteps)
        {
            var name=Line(step,16,"#FFE6A4",true);
            name.HorizontalAlignment=HorizontalAlignment.Center;
            forgePhases.Add(name);
            progress.Children.Add(new UI.TrailPanel{Child=name,Padding=new Thickness(4,8,4,10),Margin=new Thickness(2,0,2,0)});
        }
        Options.Children.Add(progress);
        workScene=PixelScene(Anvil(job.Design,0,0,0),648,192);
        workScene.Cursor=System.Windows.Input.Cursors.Hand;
        workScene.ToolTip="Пробел или щелчок по сцене";
        workScene.MouseLeftButtonDown+=(_,e)=>{ e.Handled=true;HammerDown(); };
        var track=new Canvas {Width=BarLength,Height=39,Background=Ink("#261C25"),Margin=new Thickness(0,7,0,2)};
        Options.Children.Add(track);
        track.Cursor=System.Windows.Input.Cursors.Hand;
        track.MouseLeftButtonDown+=(_,e)=>{e.Handled=true;if(activeJob==job)HammerDown();};
        Border Marker(double x,double width,double height,string color)
        {
            var bar=new Border {Width=width,Height=height,Background=Ink(color)};
            Canvas.SetLeft(bar,x);Canvas.SetTop(bar,20-height/2);
            track.Children.Add(bar);
            return bar;
        }
        Marker(0,BarLength,5,"#A5543A");
        for(int i=1;i<20;i++) Marker(i*BarLength/20,2,i%5==0?18:8,"#905131");
        targetZone=Marker(0,0,25,"#DD872E");
        strikeCentre=Marker(0,rhythm.Bullseye*2*BarLength,32,"#FFED92");
        hammer=new Border {Width=9,Height=37,BorderBrush=Ink("#E7FFF3"),Background=Ink("#229D91"),BorderThickness=new Thickness(2)};
        Canvas.SetTop(hammer,1);track.Children.Add(hammer);
        rhythmStatus=Line("",16,"#FFEBBA",true);
        rhythmStatus.HorizontalAlignment=HorizontalAlignment.Center;
        rhythmStatus.Margin=new Thickness(4);
        Options.Children.Add(rhythmStatus);
        var strike=Choice("Нагреть",HammerDown);
        strike.Background=Ink("#236343");
        strike.HorizontalContentAlignment=HorizontalAlignment.Center;
        strikeVerb=(TextBlock)strike.Content;
        UpdateStation();
        var cost=Line(job.Costs,14,"#FFE5B3");
        cost.Margin=new Thickness(4,2,4,4);
        Options.Children.Add(cost);
        DeadlineWarning(Chronicle.SmithMinutes);
        TextBlock? speedLabel=null;
        var speed=Choice(slow?"Обычный темп":"Медленный темп",()=>{
            if(rhythm==null)return;
            double beats=rhythmElapsed/rhythm.Period;
            rhythm.SetSpeed(slowHammer=!slowHammer);
            rhythmElapsed=beats*rhythm.Period;
            rhythmStart=Seconds-rhythmElapsed;
            if(speedLabel!=null)speedLabel.Text=slowHammer?"Обычный темп":"Медленный темп";
        });
        speedLabel=(TextBlock)speed.Content;
        SkipRhythm(job);
        Choice("Вернуться без затрат   ·   Esc",job.Return);
        displayedStrike=-1;
        readyToStrike=null;
        lastStrike=-1;
        rhythmElapsed=0;
        rhythmStart=Seconds;
    }

    private static readonly string[] ForgeSteps=["Нагрев","Обух","Кромка","Закалка"];
    private void UpdateStation()
    {
        if(rhythm==null || targetZone==null || strikeCentre==null)return;
        for(int i=0;i<forgePhases.Count;i++)
        {
            bool now=i==rhythm.Hits;
            var text=forgePhases[i];
            text.Text=(rhythm.Centred(i)?"★  ":i<rhythm.Hits?"✓  ":"")+ForgeSteps[i];
            text.Foreground=Ink(now?"#582729":rhythm.Centred(i)?"#FFE891":"#FFF5CB");
            ((UI.TrailPanel)text.Parent).Finish=now?UI.TrailFinish.Honey:
                i<rhythm.Hits?UI.TrailFinish.Green:UI.TrailFinish.Cocoa;
        }
        targetZone.Width=rhythm.Window*2*BarLength;
        Canvas.SetLeft(targetZone,(rhythm.Target-rhythm.Window)*BarLength);
        Canvas.SetLeft(strikeCentre,(rhythm.Target-rhythm.Bullseye)*BarLength);
        targetZone.Background=Ink(rhythm.Cooling?"#258FA6":"#DC7924");
        strikeCentre.Background=Ink(rhythm.Cooling?"#A5FFFE":"#FFF39B");
        readyToStrike=null;
        bool order=activeJob?.Design=="leta";
        rhythmStatus!.Text=(rhythm.Cooling?"←   Лови отметку на обратном ходу":
            order?"Попади в цветную зону   →":"Попади в яркий центр   →")+
            (order?$"       {rhythm.Hits} / {ForgeBeat.Required}":$"       ★  {rhythm.Centres} / {rhythm.StarsNeeded}");
    }

    private void UpdateBeat()
    {
        if(rhythm==null || hammer==null) return;
        rhythmElapsed=Seconds-rhythmStart;
        bool ready=rhythm.Ready(rhythmElapsed);
        // Keep the hit and its scoring zone together until the next sweep.
        // This is especially important when the last sweep changes direction.
        double phase=ready?rhythm.Phase(rhythmElapsed):rhythm.LastPhase;
        double sinceStrike=Seconds-lastStrike;
        if(activeJob!=null && workScene!=null)
        {
            int frame=(int)(rhythmElapsed*8)%6;
            int swing=sinceStrike switch {<.07=>1,<.135=>2,<.21=>3,<.28=>4,_=>0};
            int piece=rhythm.Hits==3 && sinceStrike<.28?2:rhythm.Hits;
            int picture=piece*100+swing*10+frame;
            if(picture!=displayedStrike)
            {
                displayedStrike=picture;
                workScene.Source=Anvil(activeJob.Design,piece,frame,swing);
            }
        }
        Canvas.SetLeft(hammer,Math.Round(phase*BarLength-hammer.Width*.5));
        if(readyToStrike!=ready)
        {
            if(ready)UpdateStation();
            readyToStrike=ready;
            string action=rhythm.Stage switch {0=>"Снять с огня",3=>"Охладить",_=>"Ударить"};
            strikeVerb!.Text=ready?action+"    ·    Пробел":
                rhythm.Centred(rhythm.Hits-1)?"★   В центр!":"✓   Попадание";
        }
        hammer.Opacity=1;
        hammer.Background=Ink(!ready?"#317957":Math.Abs(phase-rhythm.Target)<=rhythm.Bullseye?
            "#E89324":Math.Abs(phase-rhythm.Target)<=rhythm.Window?"#1D736B":"#B95042");
    }

    private void HammerDown()
    {
        if(rhythm==null || activeJob is not {} job)return;
        // Judge the frame the player actually saw, not a future position.
        if(rhythm.Strike(rhythmElapsed))
        {
            gameAudio.PlayCue("forge-"+Math.Min(3,rhythm.Hits));
            lastStrike=Seconds;
            if(rhythm.Complete)
            {
                var grade=rhythm.Grade;
                EndBeat();
                job.Complete(grade);
                SaveJourney();
            }
            else
            {
                var cell=forgePhases[rhythm.Hits-1];
                bool star=rhythm.Centred(rhythm.Hits-1);
                cell.Text=(star?"★  ":"✓  ")+ForgeSteps[rhythm.Hits-1];
                cell.Foreground=Ink(star?"#FFE891":"#FFF5CB");
                ((UI.TrailPanel)cell.Parent).Finish=UI.TrailFinish.Green;
                Flutter(cell,true);
                rhythmStatus!.Text=$"{rhythm.Hits} / {ForgeBeat.Required}   ·   "+(rhythm.Cooling?
                    "Следующий ход справа налево  ←":"Дождись следующего хода  →");
                UpdateBeat();
            }
        }
        else if(rhythm.Failed)
        {
            gameAudio.PlayCue("wood");
            int missed=rhythm.Stage;
            bool early=rhythm.TimingError<0;
            var track=(Canvas)hammer!.Parent;
            var still=workScene!.Source;
            Sheet(ForgeSteps[missed]+"   ·   Промах",early?
                "Рано. Дождись цветной зоны. Материалы целы.":"Поздно. Нажми чуть раньше. Материалы целы.");
            PixelScene(still,648,192);
            Options.Children.Add(track);
            track.IsHitTestVisible=false;
            Flutter(track,false);
            Choice("Повторить ритм",()=>ForgeRound(job,slowHammer));
            Choice("Медленный темп",()=>ForgeRound(job,true));
            SkipRhythm(job);
            Choice("Вернуться без затрат",job.Return);
        }
    }

    private void SkipRhythm(SmithJob job)
    {
        string terms=job.Tempering?$"{story.TemperChance}% успеха":job.Design=="leta"?"без бонусного угля":"полный расход сырья";
        Choice("Обычная ковка без игры   ·   "+terms,()=>job.Complete(Metalwork.Standard));
    }

    private void ForgeWithoutRhythm()
    {
        if(!story.ForgeOrder()) return;
        gameAudio.PlayCue("forge-3");
        Workshop("Клинок готов. Отнеси его в архив Леты.","leta");
    }
}
