# Nível da Lanterna ("Apagão") — Design

## Intenção
O nível depois da torre de ventilação. O jogador já sabe jogar a dois, por isso o nível abre com um puzzle
simples e depois tira-lhe tudo: a luz, a música e o O.T. O Rob fica sozinho no escuro só com a lanterna,
recupera o O.T e, no fim, os dois religam o laboratório. A lanterna é a mecânica nova e cada sala ensina
uma forma de a usar (revelar, manter iluminado, distinguir o falso do verdadeiro, iluminar à distância
enquanto se controla o outro).

## Objetivos
- Um momento de apagão marcante: luz, música e O.T acabam ao mesmo tempo que o Rob apanha a lanterna.
- Corredor longo e escuro com salas espaçadas, mensagens nas paredes que só a lanterna revela.
- Puzzles com a lanterna: sensor de luz, plataformas falsas, e o final a dois (disjuntores no escuro).
- O nível inteiro feito por nós (sem salas vazias para outros).

## Fora de âmbito (por agora)
- Sons de susto e sons finais (fica um campo de AudioClip vazio onde fizer sentido; o utilizador procura os sons).
- Paredes/arte finais (paredes normais do ProBuilder).
- Sistema de save.

## Anti-objetivos
- A energia do laboratório voltar quando se põe a bateria no O.T.
- Morrer depois do apagão "desfazer" o apagão (luz voltar, O.T reviver).
- Conseguir trocar para o O.T ou usar o elevador durante o apagão.
- Luz da GrayMap (sol/ambiente) a entrar e estragar o escuro depois de juntar as cenas.

## Abordagens consideradas
**Puzzle final** (o utilizador escolheu a 1):
1. Disjuntores no escuro — alavancas altas (só o O.T chega, com propulsor), cada uma só funciona enquanto
   o seu sensor de luz está iluminado pelo Rob parado. *Escolhida:* junta todas as mecânicas do nível.
2. Fusíveis — escondidos, revelados pela lanterna, levados pelo O.T com o braço magnético.
3. Cabo de laser — desviar um laser até ao quadro. Mais original mas muito mais trabalho a afinar.

**Energia**: um único estado de energia do laboratório (luzes, música, elevador), com a bateria do O.T
**separada** (é dele, não mexe no laboratório). Escolhido pelo utilizador.

**Onde fica**: cena separada, depois junta-se à GrayMap a seguir ao elevador de saída do Nível 2
(como foi feito com o Nível 2). Escolhido pelo utilizador.

## Fluxo do jogador
1. **Chegada** — elevador a tocar música, luzes normais. O.T segue o Rob.
2. **"Duas mãos"** — sala da lanterna com duas portas seguidas.
   - Porta 1 abre com placa de pressão (o O.T fica em cima).
   - Ao passar a porta 1: O.T faz som de bateria fraca, as luzes piscam ~2–3 s e voltam ao normal.
   - Porta 2 abre com uma alavanca do outro lado que só o Rob alcança. Lá dentro está a lanterna
     (ModulePickup só para o Rob).
3. **Apagão** (no instante em que o Rob apanha a lanterna): energia do laboratório OFF → luzes apagam,
   música do elevador para, elevador bloqueado; bateria do O.T acaba (fica parado, não dá para trocar
   para ele); som de porta a abrir ao longe; a porta do corredor abre.
4. **Corredor longo** às escuras, salas espaçadas. Mensagens nas paredes visíveis só enquanto a lanterna
   aponta para elas (texto definido no design; placeholders, o utilizador troca depois).
5. **Sala do sensor de luz** — iluminar um sensor do outro lado de um fosso estende uma ponte; a ponte
   recolhe quando o sensor deixa de estar iluminado. O Rob tem de manter a luz no sensor enquanto atravessa
   (a lanterna aponta para a mira mesmo a andar). Do outro lado, a porta para a sala seguinte.
6. **Plataformas falsas** — plataformas sobre um fosso, todas iguais no escuro. Com a luz, as falsas
   desaparecem (as verdadeiras ficam). Cair = morrer. No fim, uma alavanca abre a sala da bateria.
7. **Sala da bateria** — o Rob apanha a bateria, volta ao O.T e coloca-lha. O O.T liga (volta a seguir e a
   poder ser controlado). A energia do laboratório continua OFF.
8. **Disjuntores no escuro** (os dois) — 3 disjuntores em sítios altos, só alcançáveis pelo O.T com o
   propulsor; cada um só aceita ser puxado enquanto o seu sensor de luz está iluminado. O jogador estaciona
   o Rob (F), aponta a lanterna ao sensor, troca para o O.T e puxa o disjuntor. Um dos sensores pisca
   (TimedActivator), para dar um pouco de pressão. Com os 3 ligados, a alavanca principal do quadro elétrico
   religa a energia: luzes, música, elevador.
9. **Saída** — elevador de saída para o próximo nível (requer energia ON e as duas personagens).

## Regras
- **Mortes depois do apagão**: renasce no último checkpoint, no escuro; a energia não volta, o O.T não
  revive, a lanterna continua com o Rob. Mortes depois de pôr a bateria: o O.T continua ligado.
- **Bloqueios durante o apagão**: CharacterSwitcher não deixa trocar para o O.T sem bateria; os botões
  dos elevadores não funcionam sem energia (mostram um prompt tipo "Sem energia").
- **Lanterna com o Rob não selecionado** — já implementado (verificado em `Flashlight.cs`): é um
  interruptor, fica acesa ao trocar de personagem, e quando o Rob não é controlado mantém a última direção
  se estiver parado. Para estacionar o Rob usa-se o F (deixa de seguir).

## O que é preciso de código novo
- **LabPower** — estado de energia do laboratório (IActivationSource, ON/OFF). Não é IResetlable (resets e
  checkpoints não o mexem). Tem eventos para quem precisa.
- **Luzes do laboratório** — componente que liga/desliga as luzes com a energia e sabe fazer o "piscar"
  temporário. No apagão também baixa a luz ambiente (RenderSettings) e a repõe ao religar; isto resolve o
  problema da luz da GrayMap quando o nível for para lá. O nível deve ser fechado (sem aberturas para o sol).
- **Música do elevador** — AudioSource que para com a energia OFF e volta com ON.
- **Elevador sem energia** — o requisito de partida do elevador passa a incluir LabPower (via
  ActivationRequirement já existente, ou campo novo no ElevatorButton com o prompt "Sem energia").
- **RobotPowerUp: desligar** — hoje só liga. Precisa de PowerOff (desliga os componentes; se o O.T
  estiver a ser controlado, o controlo passa para o Rob) e de poder religar depois (bateria).
- **Gatilho do apagão** — ao apanhar a lanterna: energia OFF, O.T OFF, som de porta, abrir a porta do
  corredor. Precisa de saber quando o ModulePickup foi apanhado (evento novo no ModulePickup ou um
  IActivationSource à parte).
- **Gatilho de "aviso"** — ao passar a porta 1: som de bateria fraca + luzes piscam.
- **Bateria do O.T** — objeto que o Rob apanha (E) e entrega ao O.T (E com o O.T à frente) → liga o O.T.
- **Disjuntor** — alavanca que só pode ser puxada enquanto um requisito está cumprido (o sensor de luz).
  Pode ser um campo de requisito opcional no Lever (prompt "Está escuro demais" quando bloqueado).

## Reutilizado sem mudanças
Door + ActivationRequirement, PressurePlate, Lever, LightSensor, RevealWhenLit (mensagens e plataformas
falsas, com `invert`), MovingPlatform (ponte), TimedActivator, ElevatorMover, Checkpoint/KillZone,
ModulePickup.onlyFor (lanterna só para o Rob, propulsor só para o O.T).

## Construção
- Feito como o Nível 2: script de editor que constrói `Assets/Scenes/Level3_Blackout.unity` a partir de
  uma cópia da GrayMap (mantendo GeneralObjects), paredes finas viradas para dentro num ProBuilderMesh.
  Depois um segundo script move o nível para a GrayMap, alinhado com o elevador de saída do Nível 2.
  Os scripts de editor são apagados pelo utilizador antes do commit.
- Os sons ficam como campos vazios onde houver (bateria fraca, porta ao longe, apagão, religar).
- NavMesh: o utilizador faz o bake depois de juntar.

## Decisões que deixei ao construtor
- Medidas exatas das salas e do corredor (corredor ~60–80 m, salas espaçadas).
- Número de plataformas falsas, posição dos sensores, alturas dos disjuntores (afinadas para o propulsor).
- Texto das mensagens das paredes (placeholders).
- Onde ficam os checkpoints (um por sala, pelo menos antes das plataformas falsas e dos disjuntores).
