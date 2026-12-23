using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void UpdateTrialPrompt()
    {
        var combat = runManager.Combat;
        var room = combat.Grid.Room;
        if (room is { IsCleared: true, ExitConsumed: false, GateOpenProgress: >= 1, Trial: { Claimed: false } trial }
            && (combat.IsPositionVisible(room.Exit) || combat.IsPositionExplored(room.Exit)))
        {
            ApproachTrialButton.Visibility = Visibility.Visible;
            ApproachTrialButton.Content = $"G   ·   {trial.Title}   +{GateTrial.Reward} зол.";
        }
        else ApproachTrialButton.Visibility = Visibility.Collapsed;
    }

    private void ApproachTrial_Click(object sender, RoutedEventArgs e)
    {
        if (ApproachTrialButton.IsVisible && !TrialOverlay.IsVisible) ApproachObject(RoomObject.Mechanism);
    }

    private void ShowGateTrial()
    {
        if (runManager.Combat.Grid.Room.Trial is not { Claimed: false } trial) return;
        TrialOverlay.Visibility = Visibility.Visible;
        BattleGrid.IsEnabled = false;
        TrialCaption.Text = $"НЕОБЯЗАТЕЛЬНО     ·     +{GateTrial.Reward} ЗОЛОТА";
        TrialTitle.Text = trial.Title;
        TrialRules.Text = trial.Rules;
        TrialWheels.Children.Clear();
        for (int i = 0; i < trial.Count; i++)
        {
            int index = i;
            var button = new Button
            {
                MinHeight = 99, Margin = new Thickness(4), Padding = new Thickness(5),
                FontSize = 17, FontWeight = FontWeights.SemiBold
            };
            button.Click += (_, _) => TurnGateWheel(index);
            TrialWheels.Children.Add(button);
        }
        PaintTrial(trial, "Нажимай кнопки мышью или цифрами. Можно уйти через врата в любой момент.");
        TrialWheels.Children[0].Focus();
    }

    private void PaintTrial(GateTrial trial, string note)
    {
        TrialNote.Text = note;
        for (int i = 0; i < trial.Count; i++)
        {
            var button = (Button)TrialWheels.Children[i];
            var content = new StackPanel();
            if (trial.IsSky)
            {
                var icon = new Image { Source = VelisArt.SealIcon(trial.Glyph(i)), Width = 46, Height = 46 };
                RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.NearestNeighbor);
                content.Children.Add(icon);
            }
            content.Children.Add(new TextBlock { Text = trial.IsSky ? $"{i + 1} · {trial.Label(i)}" : $"[ {i + 1} ]\n{trial.Label(i)}", TextAlignment = TextAlignment.Center, LineHeight = 28 });
            button.Content = content;
            button.Background = new SolidColorBrush(trial.Matched(i) ? Color.FromRgb(35, 83, 82) : Color.FromRgb(128, 57, 34));
            button.BorderBrush = trial.Matched(i) ? Brushes.MediumAquamarine : Brushes.Coral;
            button.Foreground = Brushes.White;
            button.IsHitTestVisible = button.Focusable = !trial.Claimed;
            System.Windows.Automation.AutomationProperties.SetName(button, $"{i + 1} · {trial.Label(i)}");
        }
        TrialReset.Visibility = TrialHint.Visibility = trial.Claimed ? Visibility.Collapsed : Visibility.Visible;
        if (trial.Claimed) TrialOverlay.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    private void TurnGateWheel(int index)
    {
        if (!TrialOverlay.IsVisible || runManager.Combat.Grid.Room.Trial is not { Claimed: false } trial ||
            index < 0 || index >= trial.Count) return;
        trial.Turn(index);
        if (runManager.TryClaimTrial())
        {
            gameAudio.PlayCue("gold");
            TrialCaption.Text = "МЕХАНИЗМ ОТКРЫТ";
            PaintTrial(trial, $"{trial.Reaction}   +{GateTrial.Reward} золота.");
            RenderBattle();
        }
        else
        {
            gameAudio.PlayCue(trial.IsSky ? "resonance" : "valve");
            int matched = Enumerable.Range(0, trial.Count).Count(trial.Matched);
            PaintTrial(trial, (trial.IsSky ? "Руны на месте" : "Огни погашены") + $"   {matched} из {trial.Count}");
        }
    }

    private void TrialReset_Click(object sender, RoutedEventArgs e)
    {
        if (runManager.Combat.Grid.Room.Trial is not { Claimed: false } trial) return;
        trial.Reset();
        PaintTrial(trial, "Ещё одна попытка. Монеты не потрачены.");
        gameAudio.PlayCue("page");
    }

    private void TrialHint_Click(object sender, RoutedEventArgs e)
    {
        if (runManager.Combat.Grid.Room.Trial is { Claimed: false } trial) TrialNote.Text = trial.Hint;
    }

    private void CloseTrial_Click(object sender, RoutedEventArgs e)
    {
        TrialOverlay.Visibility = Visibility.Collapsed;
        lastAnimationFrame = System.Diagnostics.Stopwatch.GetTimestamp();
        BattleGrid.IsEnabled = true;
        BattleCanvas.Focus();
        RenderBattle();
    }
}
