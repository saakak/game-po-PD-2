using System.IO;
using System.Text.Json;
using System.Windows;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void SuspendRun_Click(object sender, RoutedEventArgs e)
    {
        if (!PauseOverlay.IsVisible || !runManager.CanSuspend) return;
        try { saveService.SuspendRun(runManager); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SuspendNote.Text = saveService.HasSuspendedRun
                ? "Уже есть сохранённый спуск. Сначала продолжи его из меню."
                : "Не удалось записать спуск в SaveData. Можно повторить или продолжить игру.";
            return;
        }
        pendingRoomObject = null;
        SwitchScreen(GameScreenState.MainMenu);
    }

    private void ResumeDescent_Click(object sender, RoutedEventArgs e)
    {
        if (currentScreen != GameScreenState.MainMenu) return;
        try { runManager = saveService.ResumeRun(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException
            or ArgumentException or JsonException or KeyNotFoundException)
        {
            DescentLoadNote.Text = "Не удалось открыть SaveData/descent-v1.json. Проверь доступ к файлу и версию сохранения. Файл не изменён.";
            DescentLoadNote.Visibility = Visibility.Visible;
            return;
        }

        currentRunRecorded = isEnemyPhaseAnimating = tutorialActive = false;
        TutorialBannerBorder.Visibility = Visibility.Collapsed;
        pendingRoomObject = null;
        hoveredCell = targetedCell = null;
        hoveredUnit = targetedEnemy = null;
        activeEffects.Clear();
        BattleCanvas.BeginAnimation(OpacityProperty, null);
        renderer.ResetPan();
        lastAnimationFrame = System.Diagnostics.Stopwatch.GetTimestamp();
        SwitchScreen(GameScreenState.Battle);
        BattleCanvas.Focus();
    }
}
