namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    internal string Mastery=>Name switch { "Мечник"=>"Таран щитом", "Друид"=>"Натиск Мороша", _=>"Отскок" };
    internal int MasterRank=>Get(Mastery);
    internal int MasterWait=>Math.Max(1,(MasterRank>=5?1:MasterRank>=3?2:3)-(Wears("glow")?1:0));
    internal int TrapCost=>Math.Max(0,CaveEncounter.SpikeDamage-3*Math.Clamp(Get("Чутьё"),0,MaxRank("Чутьё"))-(Wears("fleece")?3:0));
    internal int GuardStrength=>2*Get("Закалка")+(Wears("plate")?3:Pair==GearPair.Watch?GearPair.Guard:0);
    internal int BearStrike=>12+BearGrowth*2+TechniqueRank*2;
    internal int MasterDamage=>(Name=="Друид" ? BearStrike+8:BasicDamage)+4*MasterRank+(Wears("twin")?8:0);
    internal int ChargeLength=>MasterRank>=3?4:3;
    internal string MasterRule=>Name switch
    {
        "Мечник"=>"Вплотную. Толкает врага на одну клетку и прерывает замах. За спиной врага должно быть свободно.",
        "Друид"=>$"Морош пробегает до {ChargeLength} клеток и бьёт вместо своего обычного хода. С III ступени прерывает замах.",
        _=>"Выстрел по прямой. Герой отступает на две клетки. Противник завершает удар по старой цели."
    };
    internal int ExpeditionCost(int energy)=>energy==0?0:Math.Max(1,energy-2*Get("Привал"));
    private static bool Passive(string id)=>id is "Чутьё" or "Закалка" or "Первый шаг" or "Привал";
    private static bool Advanced(string id)=>Passive(id) || id is "Таран щитом" or "Натиск Мороша" or "Отскок";
    private static int MasteryLevel(string id,int rank)
    {
        ReadOnlySpan<int> levels=id switch
        {
            "Чутьё"=>[7,11,16,22,32],
            "Первый шаг"=>[9,14,19,25,35],
            "Закалка"=>[10,15,20,28,40],
            "Привал"=>[8,14,19,24,30],
            _=>[6,10,14,20,26]
        };
        return levels[Math.Clamp(rank,0,4)];
    }
}
