#nullable disable
using System.Windows;
using System.Windows.Input;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    private void Dusk()
    {
        void At(int hour){State.Minutes=hour*60;tick(8);}
        var art=new VelisArt(128,100);
        art.House();
        var day=art.Image();
        var evening=DuskPalette.For(day,SkyTone.Night,NightDetail.Home);
        var plain=DuskPalette.For(day,SkyTone.Night);
        int[] Data(BitmapSource sprite)
        {
            var data=new int[sprite.PixelWidth*sprite.PixelHeight];
            sprite.CopyPixels(data,sprite.PixelWidth*4,0);
            return data;
        }
        var original=Data(day);var late=Data(evening);var baseTone=Data(plain);
        Test(ReferenceEquals(day,DuskPalette.For(day,SkyTone.Day,NightDetail.Home)) &&
            ReferenceEquals(evening,DuskPalette.For(day,SkyTone.Night,NightDetail.Home)) &&
            late.Zip(original).All(p=>(p.First>>>24)==(p.Second>>>24)) &&
            late.Zip(baseTone).Count(p=>p.First!=p.Second)>100,"same silhouette, distinct night windows, cached");
        var second=new VelisArt(128,100);
        second.House();
        var copy=second.Image();
        Test(DuskPalette.Prepare(copy,SkyTone.Night,NightDetail.Home) &&
             !DuskPalette.Prepare(copy,SkyTone.Night,NightDetail.Home) &&
             !DuskPalette.Prepare(copy,SkyTone.Day,NightDetail.Home),"one preparation per tone and detail");
        for(int i=0;i<8;i++)
        {
            var other=new VelisArt(128,128);
            other.Ground(i*128,128);
            var terrain=other.Image();
            DuskPalette.Prepare(terrain,SkyTone.Night,NightDetail.None);
            DuskPalette.Prepare(terrain,SkyTone.Sunset,NightDetail.None);
        }
        Test(Data(DuskPalette.For(copy,SkyTone.Night,NightDetail.Home)).SequenceEqual(late) &&
             Data(evening).SequenceEqual(late) && Data(copy).SequenceEqual(original),"pooled conversion keeps all frozen pixels");
        foreach(var role in new[]{"Мечник","Крюкарь","Друид"})
        {
            New(role);
            var nav=(WorldNavigation)get("navigation");
            Test(!nav.CanStand(State,new(4,5)) && !nav.CanStand(State,new(13,5)) &&
                !nav.CanStand(State,new(15,7)) && nav.CanStand(State,new(9,7)),role+" home solids");
            At(8);Shot("fireside-"+role);At(21);Shot("evening-"+role);
            Go("Угол героя");
            if(role=="Друид")Pick("Покормить");else Back();
            Go("Постель");Pick("Спать до");Test(State.Hour==8,"sleep");
            Go("Выйти на улицу");Teach();
            if(role=="Мечник")
            {
                Walk(15,25);At(10);Shot("new-street");At(18);Shot("dusk-street");At(22);Shot("night-street");
                var clock=(System.Windows.Controls.Image)w.FindName("JourneyClock");
                var map=get("localGround");
                Test(clock.Source!=HudArt.Clock && map!=null,"night clock");
                At(7);
                Test(clock.Source==HudArt.Clock && map!=get("localGround"),"day clock and new local map at dawn");
                At(22);
                Walk(8,24);Shot("night-cottage");
                Walk(24,22);Shot("night-smith");
                Go("Кузница Торна");Pick("Стать учеником");Pick("Разогреть");Pick("Придать форму");Pick("Закалить");
                Pick("Выковать •");Back();
                int power=State.Bag.Single().Power,before=State.Coins,fee=State.SmithFee;
                Go("Кузница Торна");CheckPrice("Заказать закалку",fee);Pick("Заказать закалку");
                CheckPrice("Дозорный меч",fee);Shot("coins-temper");
                Test(State.Coins==before,"no charge to inspect heat");
                Pick("Дозорный меч");
                Test(State.Bag.Single().Power==power+1 && State.Coins==before-fee,"paid temper on rare sword");
                At(12);Walk(22,11);Shot("arboretum");
                State.Flags.Add("door");State.Rank=2;
                Walk(42,25);At(21);Shot("night-square");Walk(100,25);Shot("night-tarva");
                Walk(165,25);Shot("night-irden");
                State.Region=Tideway.Isle;
                call("PlaceTraveller",new Point(9,21));At(22);Shot("night-coast");
            }
            Exit();
        }
    }
}
