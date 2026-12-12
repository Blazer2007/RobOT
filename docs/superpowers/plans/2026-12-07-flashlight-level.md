# Nível da Lanterna ("Apagão") — Plano de Implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Construir o nível do apagão numa cena própria (`Assets/Scenes/Level3_Blackout.unity`), com o código novo de energia, bateria do O.T, apagão e disjuntores.

**Architecture:** Componentes pequenos que falam pelas interfaces que já existem (IActivationSource, IRequirement, IInteractable). Um `LabPower` guarda a energia do laboratório; luzes, música e elevador ouvem-no. A bateria do O.T é o `RobotPowerUp`, separado. A cena é gerada por um script de editor, como no Nível 2.

**Tech Stack:** Unity 6000.3, URP, ProBuilder 6.1.4, C#.

**Spec:** `docs/superpowers/specs/2026-12-07-flashlight-level-design.md`

## Global Constraints
- Comentários e textos de UI em português, como no resto do projeto.
- Não fazer commits: o utilizador faz commit no GitHub Desktop. Cada "Commit" abaixo = parar e dar Summary + Description em inglês.
- Preservar CRLF nos ficheiros existentes.
- Scripts de editor (`Assets/Editor/BuildLevel3Scene.cs`, `MoveLevel3ToGrayMap.cs`) são descartáveis; o utilizador apaga antes do commit.
- Sons: campos `AudioClip` opcionais, vazios; nada pode falhar com eles a null.
- `LabPower` e o gatilho do apagão NÃO implementam IResetlable.

## Review Focus
1. Morrer depois do apagão: checkpoints do apagão sem SpawnOT, para o O.T morto ficar onde está; luz não volta.
2. Estar a controlar o O.T no instante em que ele desliga → o controlo passa sozinho para o Rob.
3. `RobotPowerUp` com `startPowered = true`: hoje o Awake desliga os componentes na mesma (bug) → o O.T começava morto.
4. Apanhar a lanterna duas vezes (largar e voltar a apanhar) → o apagão só acontece uma vez.
5. Interagir com o O.T sem bateria na mão, ou com o O.T já ligado → nada acontece, sem prompt.

Os testes EditMode do projeto só cobrem lógica pura (asmdefs Modules/Mass/Rules); estes componentes são MonoBehaviours de cena, por isso a verificação de cada tarefa é: compila sem erros (`Editor.log`) + passos de teste em Play.

---

### Task 1: Energia do laboratório (LabPower, luzes, música)

**Files:**
- Create: `Assets/Scripts/Puzzles/Power/LabPower.cs`
- Create: `Assets/Scripts/Puzzles/Power/LabPowerLights.cs`
- Create: `Assets/Scripts/Puzzles/Power/LabPowerAudio.cs`

**Interfaces:**
- Produces: `LabPower : MonoBehaviour, IActivationSource` — `[SerializeField] bool startPowered = true`; `bool IsActive`; `event Action<bool> ActivationChanged`; `void SetPowered(bool on)`.
- Produces: `LabPowerLights : MonoBehaviour` — `[SerializeField] LabPower power; Light[] lights` (vazio = todas as Light filhas); `float blackoutAmbient = 0.02f`; `void Flicker(float duration)` (pisca aleatório 0.05–0.25 s, termina no estado da energia). Guarda `RenderSettings.ambientIntensity` e `reflectionIntensity` no Start; OFF → blackoutAmbient, ON → repõe.
- Produces: `LabPowerAudio : MonoBehaviour` — `[SerializeField] LabPower power; AudioSource[] sources`; OFF → `Stop()`, ON → `Play()`.
- Produces: `LabPowerSwitch : MonoBehaviour` (`Assets/Scripts/Puzzles/Power/LabPowerSwitch.cs`) — `[SerializeField] LabPower power; MonoBehaviour sourceBehaviour` (IActivationSource); quando a fonte ativa → `power.SetPowered(true)`. Usado pela alavanca principal do quadro.

- [ ] **Step 1:** Criar os quatro ficheiros com as assinaturas acima.
- [ ] **Step 2:** Verificar: Unity compila sem erros (procurar `error CS` no fim de `%LOCALAPPDATA%\Unity\Editor\Editor.log`).

### Task 2: O.T pode desligar e religar (RobotPowerUp + CharacterSwitcher)

**Files:**
- Modify: `Assets/Scripts/Player/ModulesLogic/RobotPowerUp.cs`
- Modify: `Assets/Scripts/Player/Character_Switching/CharacterSwitcher.cs`

**Interfaces:**
- Produces: `RobotPowerUp.PowerOn()` e `RobotPowerUp.PowerOff()` públicos; `event Action PoweredOff`. `sourceBehaviour` passa a opcional (sem erro se vazio). Awake só desliga `enableOnPowerUp` se `!startPowered`.
- Produces: CharacterSwitcher: no Update, se `Current` deixou de estar disponível (IsAvailable false) → `SwitchToNext()`.

- [ ] **Step 1:** Fazer as alterações. A fonte existente continua a chamar `PowerOn()`.
- [ ] **Step 2:** Verificar compilação; na GrayMap o Terminal ainda liga o O.T como antes.

### Task 3: Disjuntor (Lever com requisito)

**Files:**
- Modify: `Assets/Scripts/Puzzles/Lever.cs`

**Interfaces:**
- Produces: campos `[SerializeField] MonoBehaviour requirementBehaviour` (IRequirement, opcional) e `string blockedPrompt = "Está escuro demais"`. `Prompt` devolve blockedPrompt quando o requisito não está cumprido; `CanInteract` exige o requisito só para LIGAR.

- [ ] **Step 1:** Fazer a alteração (resolver com `as IRequirement` no Awake).
- [ ] **Step 2:** Verificar compilação; alavancas existentes (sem requisito) funcionam igual.

### Task 4: Apagão e aviso (gatilhos)

**Files:**
- Modify: `Assets/Scripts/Interactions/ModulePickup.cs` — `public event Action<GameObject> PickedUp` disparado em `Interact` com quem apanhou.
- Create: `Assets/Scripts/Puzzles/Power/BlackoutTrigger.cs`
- Create: `Assets/Scripts/Puzzles/Power/PowerWarningTrigger.cs`

**Interfaces:**
- Produces: `BlackoutTrigger : MonoBehaviour, IActivationSource` — campos `ModulePickup pickup; LabPower power; RobotPowerUp ot; AudioClip blackoutSound, distantDoorSound; Transform distantDoorSoundPoint`. No primeiro `PickedUp`: `power.SetPowered(false)`, `ot.PowerOff()`, sons, `IsActive = true` (a porta do corredor usa ActivationRequirement nele). Ignora as vezes seguintes.
- Produces: `PowerWarningTrigger : MonoBehaviour` (trigger collider) — campos `LabPowerLights lights; float flickerDuration = 2.5f; AudioSource otLowBattery`. Primeira entrada de uma ControllableCharacter → `lights.Flicker(...)` + toca o som. Só uma vez.

- [ ] **Step 1:** Implementar.
- [ ] **Step 2:** Verificar compilação.

### Task 5: Bateria do O.T

**Files:**
- Create: `Assets/Scripts/Puzzles/Power/OTBattery.cs`
- Create: `Assets/Scripts/Puzzles/Power/OTBatterySocket.cs`

**Interfaces:**
- Produces: `OTBattery : MonoBehaviour, IInteractable` — `ControllableCharacter[] onlyFor`; `GameObject Carrier`; Prompt "E - Apanhar bateria"; ao apanhar esconde renderers e colliders.
- Produces: `OTBatterySocket : MonoBehaviour, IInteractable` (no O.T) — campos `RobotPowerUp ot; OTBattery battery`; Prompt "E - Colocar bateria"; `CanInteract` = `!ot.IsPowered && battery.Carrier == interactor` (comparar com o root da ControllableCharacter); Interact → `ot.PowerOn()`, bateria destruída.

- [ ] **Step 1:** Implementar. Confirmar que o PlayerInteractor encontra IInteractable no O.T mesmo com componentes do O.T desligados (o socket não está em `enableOnPowerUp`).
- [ ] **Step 2:** Verificar compilação.

### Task 6: Construir a cena (BuildLevel3Scene)

**Files:**
- Create: `Assets/Editor/BuildLevel3Scene.cs` — menu "RobOT/Construir cena do Nível 3 (Apagão)".

Copia a GrayMap para `Assets/Scenes/Level3_Blackout.unity`, apaga tudo menos GeneralObjects (personagens, câmara, switcher, checkpoint manager, UI), e gera `Level3_Blackout` com paredes finas (mesma técnica do Nível 2: grelha de 1 m, quads virados para dentro num ProBuilderMesh, BoxCollider de 0.2 m atrás). Iluminação: luz direcional da cena desligada, Point Lights do laboratório filhas de `LabLights`.

Planta (X para a direita, Z para cima, 1 m por unidade, pé-direito 4 m salvo indicado):
- Elevador de chegada (0,0)-(5,5) com música (AudioSource loop, clip vazio).
- Sala "Duas mãos" (5,-2)-(25,12): PressurePlate → Porta 1 (x=12); depois da porta 1 o PowerWarningTrigger; corredor estreito para o Rob com Lever → Porta 2 (x=20); FlashlightPickup (onlyFor Rob) em (23,5) com BlackoutTrigger.
- Corredor (25,3)-(105,7), escuro; 5 mensagens (TextMeshPro + LightSensor + RevealWhenLit) espaçadas a cada ~14 m; porta (x=25) aberta pelo BlackoutTrigger.
- Sala do sensor (35,7)-(55,30): fosso de x 40–50 com KillZone; LightSensor do outro lado (z=28, altura 2.5) → MovingPlatform (ponte) com `returnWhenInactive`.
- Plataformas falsas (60,7)-(85,35), pé-direito 8 m: fosso com KillZone, 4 filas × 3 plataformas (1 verdadeira por fila); falsas sem collider, com LightSensor + RevealWhenLit `invert`; Lever no fim → porta da sala da bateria.
- Sala da bateria (85,30)-(95,40) com OTBattery (onlyFor Rob).
- Quadro elétrico (95,-25)-(125,7), pé-direito 10 m: 3 disjuntores (Lever + ActivationRequirement no seu LightSensor) a 4/6/8 m de altura em plataformas só alcançáveis com o propulsor; o sensor do 3.º com TimedActivator 2/1.5 s; alavanca principal (Lever com requisito = RequirementGroup All dos 3 disjuntores) + `LabPowerSwitch` a apontar para ela.
- Elevador de saída em (125,-10) com `travelRequirementBehaviour` = ActivationRequirement no LabPower e `blockedPrompt = "Sem energia"`.
- Checkpoints: chegada; corredor; antes do fosso do sensor; antes das plataformas; quadro elétrico. Os que ficam depois do apagão e antes da bateria SEM SpawnOT.
- O.T com `startPowered = true` e OTBatterySocket. Thruster pickup (onlyFor O.T) no elevador de chegada, para o O.T o equipar logo.

- [ ] **Step 1:** Escrever o builder.
- [ ] **Step 2:** Correr o menu; verificar no Editor.log que não há erros e que a cena foi criada.
- [ ] **Step 3:** Teste em Play (o utilizador): percurso completo do spec + os 5 pontos da Review Focus.
- [ ] **Step 4:** Commit (dar mensagem ao utilizador; sem o script de editor).

### Task 7: Juntar à GrayMap (depois de o utilizador aprovar a cena)

**Files:**
- Create: `Assets/Editor/MoveLevel3ToGrayMap.cs`

Move `Level3_Blackout` para a GrayMap, alinhado com a porta do elevador de saída do Nível 2 (`Elevator_Exit`, piso de baixo), apaga o elevador de chegada da cena de teste e religa as referências às personagens da GrayMap (onlyFor, BlackoutTrigger.ot, OTBatterySocket, LabPowerLights). O `LabPower` começa ON.

- [ ] **Step 1:** Escrever e correr.
- [ ] **Step 2:** O utilizador faz o bake da NavMesh e testa a passagem Nível 2 → 3.
- [ ] **Step 3:** Commit.
