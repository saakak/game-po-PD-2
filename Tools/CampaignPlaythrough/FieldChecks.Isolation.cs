#nullable disable
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

internal sealed partial class FieldChecks
{
    private void ShowcaseIsolation()
    {
        string folder=Path.Combine(AppContext.BaseDirectory,"SaveData");
        string Manifest()=>string.Join("|",Directory.GetFiles(folder,"world-v1-*").OrderBy(p=>p)
            .Select(p=>Path.GetFileName(p)+"/"+Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)))+"/"+File.GetLastWriteTimeUtc(p).Ticks));
        string[] names=["Мечник","Друид","Крюкарь"];
        var bears=new Dictionary<string,Guid>();
        void Tutor()
        {
            if(State.Name=="Друид"){Go("Угол героя");Pick("Покормить Мороша");}
            Go("Выйти на улицу");Teach();
        }
        foreach(string role in names)
        {
            New(role);Tutor();
            bears.Add(role,State.BearId);
            Go("Доска заказов");Pick("Принять заказ");Walk(49,26);Exit();
        }
        string before=Manifest();
        Test(Directory.GetFiles(folder,"world-v1-*.json").Length==3,"three active campaigns before demo");
        void Unchanged(string step)
        {
            Test((bool)get("showing") && string.IsNullOrEmpty((string)get("savePath")) &&
                (bool)call("SaveJourney") && before==Manifest(),"no write · "+State.Name+" · "+step);
        }
        foreach(string role in names)
        {
            var control=(Button)w.FindName("ShowcaseButton");
            Test(control.IsVisible && control.IsEnabled,"demo from menu");
            control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pick(role);
            Test(State.Name==role && State.Region=="Дом" && State.BearId!=bears[role] && !State.Has("watch.taken"),"new session "+role);
            Unchanged("start");Tutor();
            Go("Доска заказов");Pick("Принять заказ");
            Go("Засов заставы");Pick("Поднять засов");
            EarnTravelGear(true);Unchanged("contracts");
            KeyPress(Key.Escape);Pick("Эпизод   ·   Три печати");Pick("Начать эпизод");
            Test(State.Name==role && State.Seals==3 && !State.Has("circle.ready"),"at rift "+role);
            Unchanged("three seals");
            KeyPress(Key.Escape);Pick("Перезапустить показ");
            Test(State.Name==role && State.Region=="Дом" && State.Seals==0 && State.Rank==0,"reset "+role);
            Unchanged("restart");
            KeyPress(Key.Escape);Pick("Завершить показ");
            Test(!(bool)get("showing") && before==Manifest(),"demo ended with three identical slots "+role);
        }
        foreach(string role in names)
        {
            call("ResumeCampaign_Click",null,new RoutedEventArgs());Pick(role);
            Test(State.Name==role && State.BearId==bears[role] && State.Has("watch.taken") && !State.Has("watch.paid") &&
                State.Seals==0 && State.X==49 && State.Y==26 && !(bool)get("showing"),"original save resumed "+role);
            Exit();
        }
    }
}
