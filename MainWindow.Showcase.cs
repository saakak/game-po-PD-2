using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    // A second starting point for the temporary session. No campaign slot is
    // loaded or copied, and the ritual, combat and ending run through normal UI.
    private void PreviewFinalChapter()
    {
        if(!activeJourney || !showing || fight!=null) return;
        Sheet("Эпизод   ·   Три печати",
            "Нэра и дозор спасены. Орен держит нижнюю дверь. Герой уже вернул малый колокол, прошёл Рай и Ад и принёс три печати на площадь.");
        Say("Эпизод заменит только текущий показ. Ритуал, бой с Древним и выбор судьбы Сердца предстоит пройти самому.");
        Choice("Начать эпизод у трещины",()=>{
            if(!showing || !activeJourney || fight!=null) return;
            var preset=new Chronicle {
                Name=story.Name,Region="Долина",X=48,Y=25,Minutes=3*1440+540,
                Rank=2,Experience=17*80,Reputation=12,Trade=Chronicle.SmithName,
                Coins=378,Training=story.Training,BearId=story.BearId,BearGrowth=4
            };
            preset.Flags.UnionWith(["awake","door","watch.taken","cave","watch.paid","blade.taken","blade.paid",
                "mine.taken","mine.pass","mine.1","mine.2","mine.3","bell.fragment","mine.paid","rift.heard",
                "rescue.taken","rescue.square","rescue.paid","nera.spoke","bell.restored","stair.open","lift.open",
                "seal.stone","choir.free","glass.open","seal.light","foundry.free","valves.open","seal.fire",
                "parcel.taken","parcel.signed","parcel.paid","inlay","visitedДолина"]);
            if(preset.Name=="Друид") preset.Flags.Add("cub.fed");
            preset.Add(preset.Technique);
            preset.Add(preset.HeroDiscipline,4);
            preset.Add("Стойкость",4);
            preset.Add("Выносливость",4);
            preset.Points=5;
            preset.BearHp=preset.BearMax;
            preset.Energy=preset.MaxEnergy;
            preset.Bag.Add(new Gear {Slot="Оружие",Name=preset.PersonalWeapon,Power=7,Rune=1,Worn=true});
            Begin(preset);
            Tell("Три печати у тебя. Вход в святилище рядом, у трещины. Нажми F.");
        });
        Choice("Остаться в текущем показе",CloseSheet);
    }
}
