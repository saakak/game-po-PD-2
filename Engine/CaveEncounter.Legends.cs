using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Progress belongs to an equipped weapon in this room, never to the bag or
// the account. The absent field in an older save means a fresh weapon.
public sealed record WeaponMemory(string Id,int Value);
internal readonly record struct LegendPulse(GridPosition At,int Amount,int Reply=-1);
internal readonly record struct LegendSplash(EnemyBase Foe,int Amount);

internal static class Legend
{
    internal const int Forge=18,Ember=9,Revenge=16,Moon=8,Finish=16,Star=14,Life=6,Reach=7;
    internal static string Rule(string id)=>id switch
    {
        "vigil"=>"Раз за бой смертельный удар врага оставит тебе или Морошу 1 ОЗ.",
        "brand"=>$"Каждый третий обычный удар даёт +{Forge} урона и бьёт соседей цели на {Ember}.",
        "abysmal"=>$"Перезвон достаёт на {Reach} клеток и лечит на {Life} ОЗ за цель, до {3*Life}.",
        "watchfire"=>$"Первый промах врага за бой вернёт ему {Revenge} урона.",
        "moonbow"=>$"Пройди 2 клетки за ход. Следующая атака бьёт на клетку дальше и на {Moon} сильнее.",
        "redsky"=>$"Обычная атака наносит +{Finish} урона, если у цели осталась треть здоровья или меньше.",
        "zenith"=>$"После Q или E обычная атака бьёт ещё на {Star} по цели и видимым врагам в 5 клетках.",
        _=>""
    };

    internal static bool ValidMemory(Chronicle hero,CaveState room)
    {
        if(room.WeaponMemory is not {} saved)return true;
        return saved.Id==hero.VisibleWeapon && room.Turn>0 && !room.AllDefeated &&
            saved.Value>0 && saved.Value<=room.Turn && (saved.Id switch
            {
                "brand"=>saved.Value<=2,
                "watchfire" or "vigil" or "moonbow" or "zenith"=>saved.Value==1,
                _=>false
            });
    }
}

internal sealed partial class CaveEncounter
{
    // Equipment cannot change while this encounter is active. Resolve its
    // persistent ID before the victory wear charge can break the weapon.
    internal string? Relic {get;}
    internal readonly List<LegendPulse> Pulses=new(3);
    internal int Memory=>State.WeaponMemory?.Value??0;
    private void Remember(int n)=>State.WeaponMemory=n>0?new(Relic!,n):null;
    internal bool MoonReady=>Relic=="moonbow" && Memory==1;
    internal int ChimeReach=>Relic=="abysmal"?Legend.Reach:ChimeRange;
    internal int ReturningLife(int targets)=>Relic=="abysmal"?
        Math.Min(Math.Max(0,State.MaxHealth-State.Hp),Math.Min(3,targets)*Legend.Life):0;

    internal int LegendBonus=>ShotRead?0:Relic switch
    {
        "brand" when Memory==2=>Legend.Forge,
        "moonbow" when MoonReady=>Legend.Moon,
        "redsky" when Enemy.CurrentHp*3<=Enemy.EffectiveMaxHp=>Legend.Finish,
        "zenith" when Memory==1=>Legend.Star,
        _=>0
    };

    internal string RelicStatus=>Relic switch
    {
        "vigil"=>Memory==0?"Спасёт от гибели":"Клятва исполнена",
        "brand"=>Memory==2?$"Удар +{Legend.Forge} · Волна {Legend.Ember}":$"До вспышки · {3-Memory} удара",
        "abysmal"=>State.ChimeSpent?"Волна прошла":$"R · {ChimeReach} кл. · +{Legend.Life} ОЗ за цель",
        "watchfire"=>Memory==0?$"Промах врага → −{Legend.Revenge}":"Огонь погас",
        "moonbow"=>MoonReady?$"Удар +{Legend.Moon} · +1 кл.":"Пройди 2 клетки",
        "redsky"=>LegendBonus>0?$"Добивание +{Legend.Finish}":$"При ⅓ ОЗ врага · +{Legend.Finish}",
        "zenith"=>Memory==0?"Заряди через Q или E":$"Звездопад · +{Legend.Star}",
        _=>""
    };

    // The preview and damage resolution share one visibility filter. A
    // second ray from the burning target prevents splash through a corner.
    internal IEnumerable<LegendSplash> Splash()
    {
        if(!Group || LegendBonus==0 || Relic is not ("brand" or "zenith"))yield break;
        bool stars=Relic=="zenith";
        var anchor=stars?Player:Enemy.Position;
        foreach(var foe in foes)
        {
            if(foe==Enemy || !foe.IsAlive || Distance(anchor,foe.Position)>(stars?5:1) ||
                !Grid.ClearSegment(anchor.X,anchor.Y,foe.GridX,foe.GridY))continue;
            yield return new(foe,stars?Legend.Star:Legend.Ember);
        }
    }

    private void StrikeWithWeapon(int damage)
    {
        int bonus=LegendBonus;
        if(bonus>0)
        {
            Pulses.Add(new(Enemy.Position,bonus));
            foreach(var splash in Splash())
            {
                var other=splash.Foe;
                int amount=Math.Min((int)other.CurrentHp,splash.Amount);
                Damage(other,amount,HitSource.Action);
                Pulses.Add(new(other.Position,amount));
            }
        }
        Damage(Enemy,damage,HitSource.Action);
        if(ShotRead)return;
        if(Relic=="brand")Remember((Memory+1)%3);
        if(Relic is "moonbow" or "zenith")Remember(0);
    }

    private void PrepareWeapon(bool technique)
    {
        if(Relic=="moonbow" && !technique && TrailThisTurn.Count(s=>s.Unit==pawn)>=2)Remember(1);
        if(Relic=="zenith" && technique)
            Remember(1);
    }

    private void ReturnFlame(EnemyBase foe)
    {
        if(Relic!="watchfire" || Memory!=0 || !foe.IsAlive)return;
        Remember(1);
        int amount=Math.Min((int)foe.CurrentHp,Legend.Revenge);
        Damage(foe,amount,HitSource.Afterglow);
        Pulses.Add(new(foe.Position,amount,Replies.Count-1));
    }

    private int KeepVow(UnitBase unit,int hp,int amount)
    {
        if(Relic!="vigil" || Memory!=0 || hp<1 || amount<hp || unit!=pawn && unit!=Bear)return amount;
        Remember(1);
        Pulses.Add(new(unit.Position,1,Replies.Count));
        return hp-1;
    }

    private void RestoreTide(int targets)
    {
        int restored=ReturningLife(targets);
        if(restored==0)return;
        State.Hp+=restored;
        HitsThisTurn.Add((pawn,HitSource.Restore,-restored,0));
        Pulses.Add(new(Player,restored));
    }
}
