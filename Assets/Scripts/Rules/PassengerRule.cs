/// <summary>
/// Quem tem de estar a bordo para a plataforma poder partir. Lógica pura, testável em EditMode.
/// </summary>
public enum RequiredPassengers
{
    Rob,   // só o Rob
    OT,    // só o O.T
    Both,  // os dois ao mesmo tempo
    Any    // basta um deles
}

public static class PassengerRule
{
    public static bool IsSatisfied(RequiredPassengers required, bool robOn, bool otOn)
    {
        switch (required)
        {
            case RequiredPassengers.Rob: return robOn;
            case RequiredPassengers.OT: return otOn;
            case RequiredPassengers.Both: return robOn && otOn;
            default: return robOn || otOn;
        }
    }
}
