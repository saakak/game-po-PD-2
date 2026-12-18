using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class SkillSoundChecks
{
    internal static void Run()
    {
        var random=new Random(802);
        CombatEngine Begin(HeroBase hero)
        {
            var c=new CombatEngine(hero);
            c.InitializeRoom(BiomeType.Training,[EnemyFactory.CreateMob(EnemyType.GraveWalker,0)],hero,1,random);
            return c;
        }
        void Try(CombatEngine c,string key,string? expected)
        {
            c.PendingVisualEvents.Clear();
            var target=c.Units.OfType<EnemyBase>().FirstOrDefault();
            var reason=c.UseHeroSkill(key,target,target?.Position,random,out _,out _,out bool played);
            var events=c.PendingVisualEvents.Where(x=>!string.IsNullOrWhiteSpace(x.Sound)).ToArray();
            if ((expected!=null)!=played || (expected==null?events.Length!=0:events.Count(e=>e.Sound==expected)!=1))
                throw new InvalidOperationException($"{key} → {expected} · {reason} · {string.Join("/",events.Select(e=>e.Sound))}");
        }
        foreach(var spell in Enum.GetValues<OracleSpell>())
        {
            var caster=new AbyssOracleHero();
            var c=Begin(caster);
            foreach(char glyph in spell.ToString()[..3])
                Try(c,glyph.ToString(),glyph switch{'Q'=>"frost",'W'=>"lightning",_=>"fire"});
            if (caster.GetCurrentSpell()!=spell)throw new InvalidOperationException(spell.ToString());
            Try(c,"R",spell.ToString());
            if(c.GetRealtimeSkillCooldown("CAST")!=5 || c.GetRealtimeSkillCooldown("R")!=5)
                throw new InvalidOperationException("R is not the same cast as the mouse button");
            Try(c,"CAST",null);
        }
        var mage=new AbyssOracleHero();
        var blocked=Begin(mage);
        foreach(char g in "QWW")mage.AddSphere(g=='Q'?ElementSphere.Q_Frost:ElementSphere.W_Lightning);
        foreach(var tile in blocked.Grid.Tiles)tile.Furnished=true;
        Try(blocked,"CAST",null);
        if(blocked.GetRealtimeSkillCooldown("R")!=0)throw new InvalidOperationException("Cooldown consumed without room for phantom");
        var sword=Begin(new SwordsmanHero());
        Try(sword,"Q",null);
        Try(sword,"W",null);
        Try(sword,"E",null);
        sword.Hero.SkillLevels["W"]=sword.Hero.SkillLevels["E"]=1;
        Try(sword,"W","guard"); Try(sword,"E","dragon");
        Try(sword,"W",null);
        var druid=new DruidHero();
        var duo=Begin(druid);
        Try(duo,"Q","teleport");
        Try(duo,"W",null); Try(duo,"R",null);
        druid.SkillLevels["E"]=druid.SkillLevels["W"]=druid.SkillLevels["R"]=1;
        Try(duo,"E",null);
        Try(duo,"R","bear-command"); Try(duo,"W","roar");
        druid.Bear.CurrentHp=0;
        Try(duo,"E","bear-return");
        Console.WriteLine("Passed 10 spell combinations, shared R cooldown, blocked summons and hero audio events.");
    }
}
