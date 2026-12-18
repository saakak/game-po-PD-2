using System.IO;
using System.Text.Json;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients.Persistence;

public partial class SaveService
{
    private string DescentPath => Path.Combine(saveDirectory, "descent-v1.json");
    internal bool HasSuspendedRun => File.Exists(DescentPath);

    internal void SuspendRun(RunManager run)
    {
        Directory.CreateDirectory(saveDirectory);
        var path = DescentPath;
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var data = run.Suspend();
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, data);
                stream.Flush(true);
            }
            // Never overwrite another run or a file that a later version cannot read.
            File.Move(temporary, path);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    internal RunManager ResumeRun()
    {
        var data = JsonSerializer.Deserialize<DescentCheckpoint>(File.ReadAllBytes(DescentPath))
            ?? throw new InvalidDataException("Пустое сохранение.");
        var run = RunManager.Resume(data);
        // Consume only after validation. A failed read or locked file leaves the slot intact.
        File.Move(DescentPath, DescentPath + ".resumed", overwrite:true);
        return run;
    }
}
