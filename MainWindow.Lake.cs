using System.Windows;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private sealed class FloatWatch(double start,Image scene,TextBlock text,bool slow)
    {
        internal readonly double Started=start;
        internal readonly Image Scene=scene;
        internal readonly TextBlock Message=text;
        internal readonly bool Slow=slow;
        internal int Prior=-1;
        internal int Frame(double now)=>(int)(Math.Max(0,now-Started)*(Slow?5:9))%32;
        internal static bool Bite(int frame)=>frame is >=21 and <29;
    }
    private FloatWatch? fishing;

    private void LakeJetty()
    {
        Sheet(NorthBank.Fishing.Title);
        PixelScene(Art("lake-intro",208,65,a=>a.CastLake(6)),624,195);
        Say(story.Ended ? (story.Beating?"Теперь в воде два отражения звонницы. Оба отбивают полдень в такт.":"Тёмный круг на дне порос кувшинками. Впервые за много лет на мостке слышен только плеск.") :
            "Ярко оставил удочку. На рукояти нацарапано «Слушай воду. Когда над площадью молчат, в глубине всё ещё звонят».");
        if(!story.FishedToday)
        {
            Say("На озере берут одного окуня в день. Удочка и наживка бесплатны. Из улова на мельнице пекут расстегай.");
            Choice("Забросить удочку",()=>CastLake(false));
            Choice("Ловить без спешки   ·   Дольше клюёт",()=>CastLake(true));
        }
        else Say("Сегодня улов уже был. Возвращайся завтра.");
        Choice("К мельнице   ·   На восток от мостка",()=>Approach("mill"));
        Choice("В яблоневый сад",()=>Approach("orchard"));
        Back();
    }

    private void CastLake(bool slow)
    {
        if(!Trail.Nearby(story,NorthBank.Fishing) || story.FishedToday){LakeJetty();return;}
        Sheet("Рыбалка   ·   Озёрный окунь","Когда поплавок нырнёт и появится «!», нажми пробел, F или кнопку «Подсечь». При промахе удочку можно сразу забросить снова.");
        var art=PixelScene(Art("lake-cast/0",208,65,a=>a.CastLake(0)),624,195);
        var stage=Line("Жди поклёвки…",17,"#FFE6A5",true);
        stage.HorizontalAlignment=HorizontalAlignment.Center;
        stage.Margin=new Thickness(0,8,7,10);
        Options.Children.Add(stage);
        Choice("Подсечь   ·   Пробел или F",PullLine);
        Choice("Смотать леску",LakeJetty);
        fishing=new FloatWatch(Seconds,art,stage,slow);
        gameAudio.PlayCue("pouch",gain:.55f);
    }

    private void RefreshFishing()
    {
        if(fishing is not {} watch)return;
        int n=watch.Frame(Seconds);
        if(n==watch.Prior)return;
        bool bite=FloatWatch.Bite(n);
        if(bite && !FloatWatch.Bite(watch.Prior))gameAudio.PlayCue("equip",gain:.55f);
        watch.Prior=n;
        watch.Scene.Source=Art("lake-cast/"+n,208,65,a=>a.CastLake(n));
        watch.Message.Text=bite?"Клюёт!   ·   Подсекай!":n>=29?"Ушла под доски. Дождись следующей поклёвки.":"Жди поклёвки…";
        watch.Message.Foreground=Ink(bite?"#88F0AF":"#FFDE92");
    }

    private void PullLine()
    {
        if(fishing is not {} watch)return;
        // Judge the frame the player actually saw, even when the dispatcher is busy.
        bool good=FloatWatch.Bite(watch.Prior);
        fishing=null;
        if(!good)
        {
            Sheet("Ушла с крючка","Дождись, когда поплавок нырнёт. Снасти на месте.");
            gameAudio.PlayCue("wood");
            Choice("Забросить ещё раз",()=>CastLake(watch.Slow));
            if(!watch.Slow)Choice("Ловить без спешки",()=>CastLake(true));
            Choice("На мосток",LakeJetty);
            Back();return;
        }
        if(!story.LandPerch()){LakeJetty();return;}
        Sheet("Есть улов!   ·   Озёрный окунь ×1");
        PixelScene(Art("perch-landed",208,65,a=>a.CastLake(32)),624,195);
        Say("Улов в рюкзаке. Можно запечь рыбу на мельнице или продать Мире в Тарве. Следующий улов завтра.");
        Choice("К мельнице   ·   Приготовить расстегай",()=>Approach("mill"));
        Back();
        gameAudio.PlayCue("resonance");
        SaveJourney();
    }

    private void MillOven(string result="")
    {
        Sheet(NorthBank.Bakery.Title);
        if(result.Length>0)Say(result);
        else Say("У мельницы общая печь. Мука уже на столе. Возьми начинку из своих запасов и сложи еду в рюкзак. Её можно съесть через I.");
        int fish=story.Get(NorthBank.Perch),fruit=story.Get("Ягоды");
        Say($"В сумке   ·   Окунь ×{fish}    Ягоды ×{fruit}");
        foreach(var food in new[]{NorthBank.FishPie,NorthBank.Bun})
        {
            bool perch=food==NorthBank.FishPie;
            int energy=story.SnackStrength(Chronicle.Snacks.Single(s=>s.Name==food).Restore);
            Illustrated(Choice($"Испечь   ·   {food}   ·   +{energy} энергии\n"+(perch?"Озёрный окунь ×1":"Ягоды ×2"),()=>{
                if(!story.Bake(food))return;
                gameAudio.PlayCue("equip");
                MillOven($"Из печи в рюкзак   ·   {food} ×1. Всего {story.Get(food)}.");
            },perch?fish>0:fruit>=2),SnackIcon(food));
        }
        Choice(story.FishedToday?"На мосток   ·   Улов завтра":"К мостку за окунем",()=>Approach("lake"));
        Choice(story.Picked(NorthBank.Orchard)?"В сад   ·   Новый урожай завтра":"В сад за ягодами",()=>Approach("orchard"));
        Choice("На Старую площадь   ·   К доске заказов",()=>Approach("board"));
        Back();
    }
}
