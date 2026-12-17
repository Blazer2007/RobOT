// Decide se a mensagem "Uma porta abriu" aparece: só quando a porta abre longe da personagem
// controlada ou fora do ecrã (se o jogador a está a ver abrir, não é preciso dizer nada).
// Uma porta mesmo ao lado nunca é anunciada, e a mesma porta não se repete antes do Cooldown
// (portas que abrem e fecham sozinhas, ex.: com um temporizador ou uma placa).
public static class DoorAnnounceRule
{
    public const float MinDistance = 8f;
    public const float NearDistance = 2.5f;
    public const float Cooldown = 10f;

    public static bool ShouldAnnounce(bool opened, float distance, bool onScreen)
    {
        return opened && distance >= NearDistance && (distance > MinDistance || !onScreen);
    }

    // secondsSinceLastAnnounce: tempo desde a última vez que ESTA porta foi anunciada
    public static bool ShouldAnnounce(bool opened, float distance, bool onScreen, float secondsSinceLastAnnounce)
    {
        return secondsSinceLastAnnounce >= Cooldown && ShouldAnnounce(opened, distance, onScreen);
    }
}
