using System.IO;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class LegendChecks
{
    private static void Check(bool ok,string detail)
    {
        if(!ok)throw new InvalidOperationException("Легенды · "+detail);
    }

    private static Chronicle Hero(string id,string name="Мечник")
    {
        var h=new Chronicle{Name=name,Region="Долина",Rank=3};
        h.Flags.Add("awake");
        h.Add(h.Mastery);
        var plan=Outfitting.Find(id)!;
        h.Bag.Add(new Gear{Slot=plan.Slot,Name=plan.NameFor(h),Blueprint=id,Power=plan.Power,
            Quality=GearQuality.Legendary,Worn=true});
        return h;
    }

    private static Chronicle Reload(Chronicle h)
    {
        string path=Path.GetTempFileName();
        try {h.Save(path);return Chronicle.Load(path);}
        finally {File.Delete(path);}
    }

    private static CaveEncounter Arena(Chronicle h,SealRoom room=SealRoom.Ancient)
    {
        h.Flags.Add("pass."+room);
        var s=new CaveEncounter(h,seal:room).State;
        s.Player=new(4,6);
        s.Enemy=new(5,6);
        s.TrapArmed=false;
        return new CaveEncounter(h);
    }

    internal static void Run()
    {
        foreach(var plan in Treasury.Legends)
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            var h=Hero(plan.Id,role);
            var f=Arena(h);
            Check(plan.Extra.Length>0 && f.Relic==plan.Id && f.RelicStatus.Length>0,"описание "+plan.Id);
            Check(!h.Snapshot().Contains("WeaponMemory") && new CaveEncounter(Reload(h)).Memory==0,"старый бой");
            h.Bag[0].Worn=false;
            Check(new CaveEncounter(h).Relic==null,"в сумке");
            h.Bag[0].Worn=true;
            h.Bag[0].Durability=0;
            Check(new CaveEncounter(h).Relic==null,"сломано");
        }
        Vow();
        Flame();
        Brand();
        Moon();
        Tide();
        Star();
        Finish();
        Signatures();
        Console.WriteLine("Легенды · 7 свойств · 21 сочетание с героем · 4 замаха, уход, ответ R и загрузка");
    }

    private static void Vow()
    {
        foreach(bool pet in new[]{false,true})
        {
            var h=Hero("vigil",pet?"Друид":"Мечник");
            var s=Arena(h).State;
            if(pet){h.BearHp=1;s.Cub=new(6,6);}else s.Hp=1;
            s.Strike=pet?s.Cub:s.Player;
            var f=new CaveEncounter(h);
            Check(f.Select(s.Enemy) && f.Memory==1 && f.Pulses.Single().Reply==0 && f.Replies.Single().Lost==0 &&
                (pet?h.BearHp:s.Hp)==1,"клятва");
            h=Reload(h);
            f=new CaveEncounter(h);
            Check(f.Memory==1 && f.Select(f.State.Enemy) && f.Pulses.Count==0 && (pet?h.BearHp:f.State.Hp)==0,
                "клятва не повторяется после загрузки");
        }
    }

    private static void Flame()
    {
        var h=Hero("watchfire");
        var f=Arena(h);
        var s=f.State;
        s.Strike=s.Player;
        int life=s.EnemyHp;
        Check(f.Select(new(3,6)) && f.Pulses.Single().Reply==0 && s.EnemyHp==life-Legend.Revenge &&
            f.HitsThisTurn.Single().Source==HitSource.Afterglow && f.ChimeReady,"огонь с промаха");
        f=new CaveEncounter(Reload(h));
        Check(f.Memory==1 && f.Select(new(4,6)) && f.Replies.Single().Result==StrikeResult.Miss &&
            f.Pulses.Count==0 && f.State.EnemyHp==s.EnemyHp,"огонь один раз");
        var low=Hero("watchfire");
        s=Arena(low).State;
        s.Strike=s.Player;s.EnemyHp=1;
        f=new CaveEncounter(low);
        Check(f.Select(new(3,6)) && f.Won && f.Pulses.Single().Amount==1 && s.WeaponMemory==null &&
            !f.CanExit && new CaveEncounter(Reload(low)).Won,"добивание и ручной выход");
    }

    private static void Brand()
    {
        var h=Hero("brand");
        var s=new CaveEncounter(h,3).State;
        s.Player=new(4,6);s.Enemy=new(5,6);s.TrapArmed=false;
        s.Guards![0].At=new(6,6);
        s.Guards[1].At=new(8,6);
        var f=new CaveEncounter(h);
        for(int i=1;i<=2;i++)
            Check(f.Select(f.Leader.Position) && f.Memory==i && f.Pulses.Count==0,"заряд "+i);
        h=Reload(h);
        f=new CaveEncounter(h);
        Check(!f.Select(f.Player) && f.Memory==2 && f.LegendBonus==Legend.Forge,"отмена не тратит заряд");
        var splash=f.Splash().ToDictionary(p=>p.Foe,p=>p.Foe.CurrentHp);
        int life=f.State.EnemyHp;
        Check(splash.Count>0 && f.Select(f.Leader.Position) && f.Memory==0 && f.Pulses.Count==1+splash.Count &&
            life-f.State.EnemyHp==h.BasicDamage+Legend.Forge &&
            splash.All(p=>p.Value-p.Key.CurrentHp==Legend.Ember),"вспышка");
        f.State.WeaponMemory=new("brand",3);
        Check(!Legend.ValidMemory(h,f.State),"неверное число ударов");
        f.State.WeaponMemory=new("vigil",1);
        Check(!Legend.ValidMemory(h,f.State),"чужая память");
    }

    private static void Moon()
    {
        var h=Hero("moonbow");
        var s=Arena(h).State;
        s.Player=new(1,6);
        var f=new CaveEncounter(h);
        Check(f.Select(new(3,6)) && f.MoonReady && f.AttackRange==2,"шаг по дуге");
        f=new CaveEncounter(Reload(h));
        int life=f.State.EnemyHp;
        Check(f.AttackProblem==null && f.Select(f.State.Enemy) && life-f.State.EnemyHp==h.BasicDamage+Legend.Moon &&
            !f.MoonReady && f.AttackRange==1,"один дальний удар мечом");
        Check(f.Select(new(2,6)) && !f.MoonReady,"один шаг не заряжает");
    }

    private static void Tide()
    {
        var h=Hero("abysmal");
        var s=Arena(h).State;
        s.Player=new(1,6);s.Enemy=new(8,6);s.Turn=1;s.ChimePattern=0;
        s.Hp-=30;
        var f=new CaveEncounter(h);
        f.AimChime();
        f.PreviewChime(s.Enemy);
        int hp=s.Hp;
        Check(f.ChimePreview?.Targets.Length==1 && f.ReturningLife(6)==3*Legend.Life && f.Select(s.Enemy) &&
            s.Hp==hp+Legend.Life && f.Pulses.Single().Amount==Legend.Life && !f.ChimeReady,"дальняя волна");
        Check(new CaveEncounter(Reload(h)).State.Hp==s.Hp,"лечение сохранено");
        s.Hp=s.MaxHealth-1;
        Check(f.ReturningLife(3)==1,"нет сверхлечения");
    }

    private static void Star()
    {
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            var h=Hero("zenith",role);
            var s=Arena(h).State;
            if(role=="Крюкарь")s.Enemy=new(6,6);
            var f=new CaveEncounter(h);
            if(role=="Крюкарь")
            {
                Check(!f.Ability() && f.Aiming && f.Memory==0 && f.Select(s.Enemy),"заряд крюком");
            }
            else Check(f.Ability(),"заряд через Q");
            f=new CaveEncounter(Reload(h));
            Check(f.Memory==1 && f.LegendBonus==Legend.Star && f.Select(f.Leader.Position) &&
                f.Memory==0 && f.Pulses.Single().Amount==Legend.Star,"Зенит · "+role);
        }
        var knight=Hero("zenith");
        var room=new CaveEncounter(knight,3).State;
        room.Player=new(4,6);room.Enemy=new(5,6);room.TrapArmed=false;
        room.Guards![0].At=new(8,6);
        var duel=new CaveEncounter(knight);
        duel.AimMastery();
        Check(duel.Select(room.Enemy) && duel.Memory==1 && duel.Splash().Any(),"звездопад от E");
    }

    private static void Finish()
    {
        var h=Hero("redsky");
        var f=Arena(h);
        var s=f.State;
        int third=(int)f.Leader.EffectiveMaxHp/3;
        s.EnemyHp=third+1;
        Check(new CaveEncounter(h).LegendBonus==0,"до порога");
        s.EnemyHp=third;
        f=new CaveEncounter(h);
        Check(f.AttackDamage==h.BasicDamage+Legend.Finish && f.Select(s.Enemy) &&
            s.EnemyHp==third-h.BasicDamage-Legend.Finish,"добивание");
    }

    private static void Signatures()
    {
        foreach(var (room,pattern,size) in new[]{
            (SealRoom.Stone,CaveEncounter.Horns,13),(SealRoom.Prism,CaveEncounter.Crown,17),
            (SealRoom.Ember,CaveEncounter.Fangs,9),(SealRoom.Ancient,CaveEncounter.Hourglass,15)})
        {
            int area=0;
            for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)
                if(CaveEncounter.PatternOffset(Math.Abs(x),Math.Abs(y),pattern))area++;
            Check(area==size,"форма "+room);
            foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
            {
                var h=Hero("brand",role);
                var s=Arena(h,room).State;
                s.EnemyHp=s.EnemyHp/2;
                s.Cub=null;
                var f=new CaveEncounter(h);
                Check(f.Select(f.Leader.Position) && f.Signature==pattern && f.Marked(f.Player) &&
                    f.Replies.Count==0,"замах до удара "+room);
                var open=f.Steps().Keys.Where(c=>c!=f.Player).ToArray();
                var warned=open.Where(f.Marked).ToArray();
                h=Reload(h);f=new CaveEncounter(h);
                Check(f.Signature==pattern && open.Where(f.Marked).SequenceEqual(warned),"загрузка замаха");
                var escape=open.Where(p=>!f.Marked(p)).OrderBy(p=>f.RouteTo(p).Count).First();
                int hp=f.State.Hp;
                Check(f.Select(escape) && f.State.Hp==hp && f.Result==StrikeResult.Miss &&
                    f.State.ChimePattern==pattern && f.Signature==0,"пойманный приём "+role+" "+room);
                f=new CaveEncounter(Reload(h));
                f.AimChime();
                f.PreviewChime(f.Leader.Position);
                var cast=f.ChimePreview;
                Check(cast?.Pattern==pattern && cast.Targets.Length==1 && f.Select(cast.Centre) &&
                    f.State.ChimeSpent && !f.ChimeReady,"отражение "+room);
            }
        }
    }
}
