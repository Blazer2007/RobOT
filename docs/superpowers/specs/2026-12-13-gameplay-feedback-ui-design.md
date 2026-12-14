# UI de jogo: mais feedback nas interações (design curto)

## Porquê
Pedido do Jorge para o protótipo: "mais feedback nas interações". Quem testa o jogo sem nós ao lado
tem de perceber sempre: **com quem está a jogar**, **o que pode usar** e **o que a sua ação fez**.

## O que já existe (não mexer, só aproveitar)
- `InteractionMessageUI` (texto "E - ..." da personagem controlada), `CrosshairUI`, `ModuleSlotsUI`,
  `PressureplateLabel`, `TimerHud`, contorno das caixas agarradas (`ChangeOutline`).
- Tudo no prefab `Assets/Prefabs/General/Canvas.prefab` (usado na GrayMap e na TestingGrounds).
- Eventos já prontos: `PlayerInteractor.FocusChanged`, `ControllableCharacter.ControlChanged`,
  `FollowInput.FollowingChanged`, `RobotPowerUp.PoweredOn/PoweredOff`, `CheckpointManager.CheckpointChanged`,
  `Door.OpenStateChanged`.

## Objetivos
1. **Realce do objeto em foco**: o objeto que o E vai usar brilha com um contorno/rim suave a pulsar.
2. **Painel da personagem** (canto inferior esquerdo): Rob e O.T, quem está a ser controlado em destaque;
   estado do O.T: "a seguir" / "parado" / "sem bateria".
3. **Mensagens curtas** a meio-baixo do ecrã que desaparecem sozinhas (~2 s): "Checkpoint",
   "Uma porta abriu" (só se a porta estiver longe/fora de vista), "O.T sem bateria", "O.T ligado".
   Qualquer script pode mostrar uma (`GameMessages.Show("...")`).
4. **Texto de interação mais claro**: tecla num destaque ("[E] Ligar alavanca"); quando o objeto
   está bloqueado (prompt que não começa por "E - ", ex.: "Está escuro demais", "Sem energia") aparece a vermelho.

## Não-objetivos
- Menu de opções, arte final, ícones desenhados (usa-se texto e blocos de cor; troca-se depois).
- Mudar a interface `IInteractable` ou os prompts de cada objeto.

## Abordagens consideradas
- **Realce**: (a) reutilizar o shader `MaterialOutlines` das caixas — só funciona em objetos com esse
  material; (b) **shader próprio de realce aditivo (rim/fresnel) acrescentado como material extra
  enquanto o objeto está em foco** — funciona em qualquer objeto sem mexer nos materiais dele; (c) pacote
  de outline de terceiros — dependência nova. **Escolhido (b).** Limitação aceite: em malhas com vários
  submeshes o material extra só cobre o último.
- **Onde montar a UI**: à mão no prefab vs. **menu de editor que acrescenta os objetos ao `Canvas.prefab`**.
  Escolhido o menu (reprodutível, igual em todas as cenas que usam o prefab).

## Como (decisões)
- Scripts novos em `Assets/Scripts/NotSoImportant/UI/` (+ shader em `Assets/Shaders/`), TextMeshPro e
  UGUI, sem pacotes novos.
- Componentes ligam-se sozinhos a Rob/O.T/CheckpointManager com `FindObjectsByType` (como o
  `InteractionMessageUI` já faz), para não depender de arrastar referências em cada cena.
- "Uma porta abriu" só aparece se a porta estiver a mais de 8 m da personagem controlada **ou** fora do
  ecrã, para não repetir o que o jogador já está a ver.
- Textos em português, como o resto do jogo.

## Para quem constrói decidir
Cores exatas, tamanhos, tempos de animação.
