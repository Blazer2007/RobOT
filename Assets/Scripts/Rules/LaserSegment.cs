/// <summary>Troço visível de um laser, em distâncias medidas desde o início do feixe.</summary>
public readonly struct LaserSegment
{
    public float Start { get; }
    public float End { get; }

    public LaserSegment(float start, float end)
    {
        Start = start;
        End = end;
    }
}
