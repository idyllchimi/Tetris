namespace Tetris.UI;

// 只接收首次按下的方向键，按住按键产生的系统重复不计入序列。
internal sealed class DirectionCode
{
    private const string Pattern = "UUDDLLRR";
    private string _recent = "";

    public void Reset() => _recent = "";

    public bool Push(Keys key, bool wasd = false)
    {
        char direction = key switch
        {
            Keys.Up => 'U',
            Keys.Down => 'D',
            Keys.Left => 'L',
            Keys.Right => 'R',
            Keys.W when wasd => 'U',
            Keys.S when wasd => 'D',
            Keys.A when wasd => 'L',
            Keys.D when wasd => 'R',
            _ => ' '
        };
        _recent += direction;
        if (_recent.Length > Pattern.Length) _recent = _recent[1..];
        if (_recent != Pattern) return false;
        Reset();
        return true;
    }
}
