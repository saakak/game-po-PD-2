using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.Persistence;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void OpenRecords_Click(object sender, RoutedEventArgs e)
    {
        DrawRecords();
        SwitchScreen(GameScreenState.Records);
        RecordsBackButton.Focus();
    }

    private void DrawRecords()
    {
        var profile = saveService.LoadProfile();
        var records = saveService.LoadRecords();
        ChronicleTotals.Children.Clear();
        void Total(ImageSource badge, string title, int value) =>
            ChronicleTotals.Children.Add(Description(badge, value.ToString(), title, size: 39));
        Total(HudArt.Steps, "Всего спусков", profile.TotalRuns);
        Total(HudArt.Crown, "Побед", profile.TotalVictories);
        Total(HudArt.Sword, "Боссов", profile.TotalBossesDefeated);
        Total(HudArt.Skull, "Врагов", profile.TotalEnemiesKilled);

        ChronicleEntries.Children.Clear();
        foreach (var record in records)
        {
            if (record != null) ChronicleEntries.Children.Add(RecordCard(record));
        }
        if (ChronicleEntries.Children.Count == 0)
            ChronicleEntries.Children.Add(Description(HudArt.Book, "Здесь появится итог следующего спуска",
                "Выбери «Спуск в лабиринт» в главном меню. История кампании хранится отдельно, в журнале героя.", size: 48));
        ClearRecordsButton.IsEnabled = records.Count > 0;
        ChronicleScroll.ScrollToTop();
        SetRecordConfirmation(false);
    }

    private Border RecordCard(RunRecord record)
    {
        var row = new DockPanel();
        row.Children.Add(BadgeImage(record.IsVictory ? HudArt.Crown : HudArt.Skull, 41));
        void Statistic(string title, string value, double width, string color, Dock side)
        {
            var field = new StackPanel { Width = width, VerticalAlignment = VerticalAlignment.Center };
            field.Children.Add(Line(value, 16, color, true));
            field.Children.Add(Line(title, 13, "#B8CAE1"));
            DockPanel.SetDock(field, side);
            row.Children.Add(field);
        }
        Statistic(record.DateText, record.IsVictory ? "Победа" : "Поражение", 195,
            record.IsVictory ? "#90E9C0" : "#FF9C87", Dock.Left);
        Statistic("Золото", record.GoldEarned.ToString(), 95, "#FFE19C", Dock.Right);
        Statistic("Боссы", record.BossesDefeated.ToString(), 90, "#D6EBF9", Dock.Right);
        Statistic("Враги", record.EnemiesKilled.ToString(), 90, "#D6EBF9", Dock.Right);
        var hero = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        hero.Children.Add(Line(record.HeroName, 16, "#FFDEAA", true));
        hero.Children.Add(Line(record.ModeName + " спуск", 13, "#B8CAE1"));
        row.Children.Add(hero);
        return Framed(row, record.IsVictory ? "#123038" : "#18253B", record.IsVictory ? "#357169" : "#394F6E");
    }

    private void SetRecordConfirmation(bool confirming)
    {
        ClearRecordsButton.Visibility = confirming ? Visibility.Collapsed : Visibility.Visible;
        ConfirmEraseButton.Visibility = confirming ? Visibility.Visible : Visibility.Collapsed;
        RecordsBackButton.Content = confirming ? "Отмена" : "Назад";
        RecordsStatus.Foreground = Ink(confirming ? "#FFC092" : "#B9CEE6");
        RecordsStatus.Text = confirming ? "Удалить все записи из списка? Общий счёт и сохранения останутся."
            : "Последние 50 спусков. Общий счёт учитывает все походы.";
    }

    private void RecordsBack_Click(object sender, RoutedEventArgs e)
    {
        if (ConfirmEraseButton.IsVisible) SetRecordConfirmation(false);
        else BackToMainMenu_Click(sender, e);
    }

    private void ClearRecords_Click(object sender, RoutedEventArgs e)
    {
        SetRecordConfirmation(true);
        RecordsBackButton.Focus();
    }

    private void ConfirmErase_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmEraseButton.IsVisible) return;
        bool erased = saveService.ClearRecords();
        DrawRecords();
        RecordsStatus.Text = erased ? "Список очищен. Общий счёт сохранён." : "Не удалось очистить список. Проверь доступ к папке SaveData.";
        RecordsBackButton.Focus();
    }
}
