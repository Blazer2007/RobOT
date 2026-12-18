/// <summary>
/// Interface pequena e opcional (ISP, como o ITargetFeedback): só as habilidades que o tutorial precisa de
/// observar a implementam. Responde por estados nomeados ("held", "attached"...) e pelo nome das teclas
/// que ela própria usa, para o texto do tutorial nunca mentir quando uma tecla muda.
/// </summary>
public interface ITutorialProbe
{
    // true/false = estado conhecido; null = esta habilidade não conhece esse nome (erro de escrita no ModuleData)
    bool? Probe(string id, AbilityContext context);

    // Nome legível da tecla de um "token" do texto ({mode} -> "C"); null = token desconhecido
    string KeyLabel(string token);
}
