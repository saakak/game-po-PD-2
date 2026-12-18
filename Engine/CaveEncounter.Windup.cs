namespace LabyrinthOfAncients.Engine;

internal sealed partial class CaveEncounter
{
    // The committed strike survives a reload. HP and turn parity only decide
    // the next windup, never the description of the current one.
    internal string? WindupName => Intent(Enemy).Strike==null ? null : Intent(Enemy).Pattern switch
    {
        0=>"Точка",
        1=>"Ряд",
        2=>"Столбец",
        3=>"Крест",
        4=>"Диагонали",
        5=>"Квадрат",
        6=>"Длинный ряд",
        7=>"Длинный столбец",
        8=>"Большой крест",
        _=>null
    };
}
