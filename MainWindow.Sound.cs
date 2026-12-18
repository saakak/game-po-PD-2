using System.Windows;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private static readonly (string Key,string Name)[] Themes =
    [
        (GameAudio.Title,"Дорога к Велису"),
        (GameAudio.Velis,"Улицы Велиса"),
        (GameAudio.Road,"Тракт и Тарва"),
        (GameAudio.Port,"Синяя гавань Лиора"),
        (GameAudio.Night,"Вечер над долиной"),
        (GameAudio.Encounter,"Обычный бой"),
        (GameAudio.Foundry,"Бой в Аду"),
        (GameAudio.Keeper,"Хранители и Древний")
    ];
    private int previewTheme, previewKeeper;

    private void RefreshMusicPreview()
    {
        previewTheme=Math.Max(0,Array.FindIndex(Themes,p=>p.Key==gameAudio.CurrentTheme));
        ThemeLabel.Text=$"♫   {Themes[previewTheme].Name}    {previewTheme+1} / {Themes.Length}";
    }

    private void NextTrack_Click(object sender,RoutedEventArgs e)
    {
        int step=sender==MusicPrevious ? -1:1;
        previewTheme=(previewTheme+step+Themes.Length)%Themes.Length;
        gameAudio.PreviewMusic(Themes[previewTheme].Key);
        RefreshMusicPreview();
    }

    private void SoundDemo_Click(object sender,RoutedEventArgs e)
    {
        string cue=sender==DemoSword ? "sword" : sender==DemoShield ? "guard" :
            sender==DemoHook ? "hook" : sender==DemoDruid ? "thorn" : sender==DemoBoss ? "Ancient-phase" :
            sender==DemoBash ? "bash":sender==DemoRush ? "rush":sender==DemoSpring ? "spring-bolt":
            RoadDungeon.All[previewKeeper++%RoadDungeon.All.Length].Rooms[^1].Boss+"-attack";
        gameAudio.PlayCue(cue);
        switch(cue)
        {
            case "sword": gameAudio.PlayCue("impact-bone",66);break;
            case "guard": gameAudio.PlayCue("shield",115);gameAudio.PlayCue("counter",255);break;
            case "hook": gameAudio.PlayCue("trap",200);break;
            case "thorn": gameAudio.PlayCue("maul",188);break;
            case "bash": gameAudio.PlayCue("impact-iron",100,gain:.82f);break;
            case "rush": gameAudio.PlayCue("impact-bone",108,gain:.82f);break;
            case "spring-bolt":gameAudio.PlayCue("impact-rock",100,gain:.82f);break;
        }
    }

    private void MixSlider_Changed(object sender,RoutedPropertyChangedEventArgs<double> e)
    {
        if(SettingsOverlay?.IsVisible!=true) return;
        gameAudio.SetVolumes(MasterVolumeSlider.Value,MusicVolumeSlider.Value,
            EffectsVolumeSlider.Value,AmbientVolumeSlider.Value);
        SettingsSavedText.Foreground=Ink("#B4C7DC");
        SettingsSavedText.Text="Нажми «Сохранить», чтобы оставить эту громкость.";
    }

    private void ExitSettings_Click(object sender,RoutedEventArgs e)
    {
        gameAudio.SetVolumes(settings);
        SettingsOverlay.Visibility=Visibility.Collapsed;
        if(Journey.IsVisible)
        {
            if(fight==null)WorldAmbience();
            else
            {
                gameAudio.SetBiome(fight.Ambience,fight.IsKeeper);
                if(fight.Won)gameAudio.Calm();
            }
            Shade.MoveFocus(new(System.Windows.Input.FocusNavigationDirection.First));
        }
        else if(PauseOverlay.IsVisible)
        {
            gameAudio.SetBiome(runManager.CurrentBiome,runManager.IsCurrentRoomBoss);
            if(runManager.Combat.Grid.Room.IsCleared)gameAudio.Calm();
            PauseSettings.Focus();
        }
        else BackToMainMenu_Click(sender,e);
    }
}
