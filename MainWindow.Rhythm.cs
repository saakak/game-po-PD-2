using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private ForgeBeat? rhythm;
    private double rhythmStart;
    private Border? hammer;
    private TextBlock? rhythmStatus;
    private double rhythmElapsed;
    private bool slowHammer;
    private const double BarLength=480;

    private sealed record SmithJob(string Design,string Label,string Costs,Action<bool> Complete,Action Return);
    private SmithJob? activeJob;
    private Image? workScene;
    private double lastStrike;
    private int displayedStrike;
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
        rhythm=null;hammer=null;rhythmStatus=null;
        activeJob=null;workScene=null;
    }

    private void BeginRhythm(bool slow)
    {
        if(story.Get("Заготовка Леты")!=1 || !story.Smith || story.OrderBlade!=null)return;
        ForgeRound(new SmithJob("leta",Chronicle.Commission,"Одна заказная заготовка. За ровный ритм Торн подарит уголь.",
            rewarded=>{
                if(!story.ForgeOrder()){ Workshop("Заказ уже закрыт или нет заготовки.");return; }
                if(rewarded)story.Add("Уголь");
                Workshop((rewarded?"Торн подарил уголь (+1). ":"")+"Клинок готов. Отнеси заказ в архив Леты.","leta");
            },()=>Workshop()),slow);
    }

    private void ForgeRound(SmithJob job,bool slow=false)
    {
        Sheet("Ритм кузницы   ·   "+job.Label);
        slowHammer=slow;
        activeJob=job;
        Say("Попади в золото 3 раза   ·   Один удар за проход");
        workScene=PixelScene(Anvil(job.Design,0,0,0),648,192);
        workScene.Cursor=System.Windows.Input.Cursors.Hand;
        workScene.ToolTip="Ударить   ·   Пробел\n"+job.Costs;
        workScene.MouseLeftButtonDown+=(_,e)=>{ e.Handled=true;HammerDown(); };
        var track=new Canvas {Width=BarLength,Height=39,Background=Ink("#261C25"),Margin=new Thickness(0,7,0,2)};
        Options.Children.Add(track);
        void Marker(double x,double width,double height,string color)
        {
            var bar=new Border {Width=width,Height=height,Background=Ink(color)};
            Canvas.SetLeft(bar,x);Canvas.SetTop(bar,20-height/2);
            track.Children.Add(bar);
        }
        Marker(0,BarLength,5,"#A5543A");
        Marker(BarLength*(.5-ForgeBeat.Window),BarLength*2*ForgeBeat.Window,28,"#FFD68F");
        for(int i=1;i<20;i++) Marker(i*BarLength/20,2,i%5==0?18:8,"#905131");
        hammer=new Border {Width=9,Height=37,BorderBrush=Ink("#E7FFF3"),Background=Ink("#229D91"),BorderThickness=new Thickness(2)};
        Canvas.SetTop(hammer,1);track.Children.Add(hammer);
        rhythmStatus=Line("0 / 3    •    Разогрев заготовки",16,"#F6D492",true);
        rhythmStatus.HorizontalAlignment=HorizontalAlignment.Center;
        rhythmStatus.Margin=new Thickness(4);
        Options.Children.Add(rhythmStatus);
        Choice("Ударить    ·    Пробел",HammerDown).Background=Ink("#17534B");
        TextBlock? speedLabel=null;
        var speed=Choice(slow?"Обычный темп":"Медленный темп",()=>{
            if(rhythm==null)return;
            double beats=rhythmElapsed/rhythm.Period;
            rhythm.SetSpeed(slowHammer=!slowHammer);
            rhythmStart=Seconds-beats*rhythm.Period;
            if(speedLabel!=null)speedLabel.Text=slowHammer?"Обычный темп":"Медленный темп";
        });
        speedLabel=(TextBlock)speed.Content;
        Choice("Обычная ковка без игры",()=>job.Complete(false));
        Choice("Вернуться без затрат   ·   Esc",job.Return);
        rhythm=new ForgeBeat(slow);
        displayedStrike=-1;
        lastStrike=-1;
        rhythmElapsed=0;
        rhythmStart=Seconds;
    }

    private void UpdateBeat()
    {
        if(rhythm==null || hammer==null) return;
        rhythmElapsed=Seconds-rhythmStart;
        double phase=rhythm.Phase(rhythmElapsed);
        if(activeJob!=null && workScene!=null)
        {
            int frame=(int)(rhythmElapsed*8)%6;
            int swing=(rhythmElapsed-lastStrike) switch {<.09=>1,<.18=>2,_=>0};
            int picture=rhythm.Hits*100+swing*10+frame;
            if(picture!=displayedStrike)
            {
                displayedStrike=picture;
                workScene.Source=Anvil(activeJob.Design,rhythm.Hits,frame,swing);
            }
        }
        Canvas.SetLeft(hammer,Math.Round(phase*(BarLength-hammer.Width)));
        hammer.Background=Ink(Math.Abs(phase-.5)<=ForgeBeat.Window?"#1D736B":"#B95042");
    }

    private void HammerDown()
    {
        if(rhythm==null || activeJob is not {} job)return;
        // Judge the frame the player actually saw, not a future position.
        if(rhythm.Strike(rhythmElapsed))
        {
            gameAudio.PlayCue("forge-"+rhythm.Hits);
            lastStrike=rhythmElapsed;
            if(rhythm.Complete)
            {
                EndBeat();
                job.Complete(true);
                SaveJourney();
            }
            else
            {
                rhythmStatus!.Text=rhythm.Hits==1?"1 / 3    •    Форма готова":
                    "2 / 3    •    Осталось клеймо";
                UpdateBeat();
            }
        }
        else if(rhythm.Failed)
        {
            gameAudio.PlayCue("wood");
            Sheet("Попробуй ещё раз","Торн · Чуть мимо. Заготовка и материалы целы.");
            ShowPiece(job.Design);
            Choice("Повторить ритм",()=>ForgeRound(job,slowHammer));
            Choice("Медленный темп",()=>ForgeRound(job,true));
            Choice("Обычная ковка без игры",()=>job.Complete(false));
            Choice("Вернуться без затрат",job.Return);
        }
    }

    private void ForgeWithoutRhythm()
    {
        if(!story.ForgeOrder()) return;
        gameAudio.PlayCue("forge-3");
        Workshop("Клинок готов. Отнеси его в архив Леты.","leta");
    }
}
