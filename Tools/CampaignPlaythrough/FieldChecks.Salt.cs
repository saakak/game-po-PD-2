#nullable disable
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void SaltShortfall()
    {
        Apprentice();
        Go("Причал Таль");Pick("Взяться за огни");
        Go("Склад сигнальных");Pick("Взять янтарное");Go("Западный створ");Pick("Зажечь западный");
        Go("Причал Таль");Pick("Получить плату за огни");Go("Причал Таль");Pick("Отплыть в Лиор");
        Go("Картограф Ильта");Pick("Взять бумагу");Go("Северный мерный");Pick("Снять оттиск");
        Go("Маяк Ракушечного");Pick("Снять оттиск");Go("Картограф Ильта");Pick("Передать оттиски");
        Go("Сундук отлива");Pick("Открыть сундук");
        Test(State.SaltCount==3 && !State.Has("salt.taken"),"found unreserved salt");
        Go("Дом моряков");Pick("Спать до 08:00");Go("Лавка Кела");Pick("Перламутр");Pick("Перламутр");Back();
        Go("Шхуна в Тарву");Pick("Вернуться в Тарву");
        Go("Тарва · Мастерская");Pick("Лавка Лиана");Pick("Кольчуга дозора");Pick("Кольчуга дозора");Back();
        Go("Кузница Торна");Pick("Открыть кузницу");Pick("Книга кузнеца");Pick("Броня");
        Pick("Панцирь отлива");Pick("Выбрать   ·   Кольчуга");Pick("Разобрать отмеченные");
        Pick("Панцирь отлива");Pick("Разобрать отмеченные");Back();Reload();
        Test(State.SaltCount==1 && State.Bag.Count(g=>g.Blueprint=="shell")==2 && State.Has("drift.open"),"two crafts used two units");
        Go("Причал Таль");Pick("Отплыть в Лиор");Go("Солевар Нис");Pick("Взяться за соль");
        Test(State.SaltGoal().Place!="drift" && State.SaltShortfallCost==25,"salt quote targets one unit");
        // Test the after-hours fallback and an empty purse with the same
        // real, already-looted chest. Only the time and purse are fixtures.
        State.Minutes=(State.Day-1)*1440+18*60+20;
        int coins=State.Coins;
        State.Coins=0;Reload();
        UseRoute("pier");Test(Option("Вернуться в Тарву"),"free escape while broke");
        Pick("Вернуться   Esc");State.Coins=coins;Reload();
        UseRoute("bunk");Test(Option("Спать до 08:00"),"night points to free bed");
        Pick("Спать до 08:00");
        UseRoute("shells");Shot("lior-restock");Pick("Лунная соль");
        Test(Option("К солевару Нису") && State.SaltCount==2 && State.Coins==coins-25,"correct replacement cost");
        Back();Reload();UseRoute("salter");Pick("Передать соль Нису");Reload();
        Go("Солевар Нис");Test(!Option("Передать соль") && State.Has("salt.paid") &&
            State.SaltCount==0 && State.Coins==coins+20 && State.Get("Парусная нить")==2,"recovered order paid once");
        Back();Exit();
    }
}
