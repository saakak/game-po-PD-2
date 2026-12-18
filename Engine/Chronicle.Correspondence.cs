namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    internal const string LetterTitle="Третий рожок";
    internal const string LetterId="third-horn";
    internal const int LetterPay=60;
    internal const int LetterTrust=2;
    internal bool LetterAvailable=>Has("postern.open") && Has("chart.paid");
    internal bool LetterDone=>Has("correspondence.paid");
    internal bool LetterPublic=>Has("correspondence.public");
    internal (string Place,string Task) LetterGoal=>!LetterAvailable || LetterDone ? ("","") :
        Has("correspondence.proof") ? ("mailSouth","Долина · Найди Тессу у южного хода тайной почты. Реши судьбу письма.") :
        Has("correspondence.taken") ? ("chart","Лиор · Покажи конверт Ильте у западной пристани. Нужны оба оттиска из «Стёртого имени».") :
        ("mailNorth","Долина · Осмотри почтовые рожки у северного лаза к западу от Тарвы.");

    internal bool FollowingLetter=>Tracking==LetterId && LetterAvailable && !LetterDone;
    internal (string Place,string Task)? LetterRoute()
    {
        if(!LetterAvailable || LetterDone || InChambers)return null;
        var (place,task)=LetterGoal;
        if(Region=="Дом")return ("street","Выйди из дома в Велисе.");
        if(Overseas && place!="chart")return ("pier","Шхуна у западного пирса отвезёт тебя в Тарву. Обратный путь оплачен.");
        if(Region=="Долина" && place=="chart")return ("harbour",Coins<Tideway.Fare?
            "До Ильты нужен билет за 1 с. Пополни кошелёк у Миры или на доске Тарвы.":
            "Отплыви от Таль в Лиор за 1 с. Обратный путь входит в цену.");
        return (place,task);
    }

    private bool AtLetterGoal(string id)=>LetterGoal.Place==id && (id=="chart"
        ? Tideway.At(this,id) : Trail.Nearby(this,Excursion.Places.Single(p=>p.Id==id)));

    internal bool TakeLetter()
    {
        if(!AtLetterGoal("mailNorth") || !Flags.Add("correspondence.taken"))return false;
        if(Tracking.Length==0)FollowJob(LetterId);
        return true;
    }
    internal bool CompareLetter()=>AtLetterGoal("chart") && Flags.Add("correspondence.proof");
    internal bool DeliverLetter(bool publish)
    {
        if(!AtLetterGoal("mailSouth") || !Flags.Add("correspondence.paid"))return false;
        if(publish)Flags.Add("correspondence.public");
        if(Tracking==LetterId)Tracking="";
        Coins+=LetterPay;
        Reputation+=LetterTrust;
        return true;
    }
}
