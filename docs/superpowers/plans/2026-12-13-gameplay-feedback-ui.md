# UI de jogo: feedback nas interações — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Dar ao jogador feedback claro: objeto em foco realçado, painel com quem controla e estado do O.T, mensagens curtas automáticas e texto de interação com tecla/bloqueado.

**Architecture:** Regras puras (formatar o prompt, decidir se uma porta é anunciada) ficam em `RobOT.Rules` com testes EditMode. Componentes de UI em `Assets/Scripts/NotSoImportant/UI/` ouvem eventos que já existem e ligam-se sozinhos com `FindObjectsByType`. Um menu de editor acrescenta os objetos novos ao `Canvas.prefab`.

**Tech Stack:** Unity 6000.3, URP, UGUI + TextMeshPro, NUnit (EditMode).

**Spec:** `docs/superpowers/specs/2026-12-13-gameplay-feedback-ui-design.md`

## Global Constraints

- Sem pacotes novos; só UGUI, TextMeshPro e um shader HLSL próprio.
- Textos em português: "a seguir", "parado", "sem bateria", "Checkpoint", "Uma porta abriu", "O.T sem bateria", "O.T ligado".
- Não mudar `IInteractable` nem os prompts dos objetos.
- O utilizador faz os commits (GitHub Desktop); os passos "Commit" são só pontos de paragem com a mensagem sugerida.
- Verificar compilação sem fechar o Unity: método do csproj temporário (`ClaudeCheck*.csproj`, apagar depois).

## Review Focus

- Objeto em foco destruído/desativado enquanto realçado (ex.: bateria consumida, lanterna apanhada) → realce sai sem erros.
- Trocar de personagem com um objeto em foco → o realce passa a seguir o foco da nova personagem, nunca ficam dois objetos realçados.
- Cena sem O.T ou sem `CheckpointManager` (TestingGrounds) → painel/mensagens funcionam com o que existe, sem NullReference.
- Várias mensagens seguidas (ex.: apagão: O.T sem bateria + porta) → mostram-se em fila, nenhuma se perde nem se sobrepõe.
- Porta que abre e fecha muitas vezes ao lado do jogador (placas) → nunca anunciada.

---

### Task 1: Regras puras + testes

**Files:**
- Create: `Assets/Scripts/Rules/PromptFormat.cs`, `Assets/Scripts/Rules/DoorAnnounceRule.cs`
- Test: `Assets/Tests/GameplayFeedbackRulesTests.cs`

**Interfaces:**
- Produces: `public static class PromptFormat { public static string Format(string prompt, out bool blocked); }`
  — `"E - Ligar alavanca"` → `"<b>[E]</b> Ligar alavanca"`, blocked=false; qualquer prompt que não comece por `"E - "` → devolvido igual, blocked=true; null/vazio → `""`, blocked=false.
- Produces: `public static class DoorAnnounceRule { public const float MinDistance = 8f; public static bool ShouldAnnounce(bool opened, float distance, bool onScreen); }`
  — true só se `opened && (distance > MinDistance || !onScreen)`.

- [ ] **Step 1: Testes** `Format_KeyPrompt_AddsKeyBadge`, `Format_BlockedPrompt_Unchanged_Blocked` ("Está escuro demais"), `Format_Null_EmptyNotBlocked`, `Announce_Closing_False`, `Announce_NearAndVisible_False` (5 m, true), `Announce_Far_True` (9 m, true), `Announce_NearButOffScreen_True` (3 m, false).
- [ ] **Step 2:** compilar o projeto de testes → falha (tipos não existem).
- [ ] **Step 3:** implementar as duas classes.
- [ ] **Step 4:** compilar; correr no Test Runner do Unity (EditMode) → 7 PASS.
- [ ] **Step 5: Commit** `Add prompt format and door announce rules`

### Task 2: Mensagens curtas (`GameMessages`)

**Files:**
- Create: `Assets/Scripts/NotSoImportant/UI/GameMessages.cs`, `Assets/Scripts/NotSoImportant/UI/GameMessageFeed.cs`, `Assets/Scripts/NotSoImportant/UI/GameFeedbackHooks.cs`

**Interfaces:**
- Produces: `public static class GameMessages { public static event Action<string> Posted; public static void Show(string text); }` (ignora null/vazio).
- Produces: `public class GameMessageFeed : MonoBehaviour` — `[SerializeField] TMP_Text label; float showTime = 2f; float fadeTime = 0.3f;` fila (`Queue<string>`), mostra uma de cada vez com fade (CanvasGroup no label), ignora a mesma mensagem já na fila; usa `Time.unscaledDeltaTime`.
- Produces: `public class GameFeedbackHooks : MonoBehaviour`: no `Start` encontra `CheckpointManager` (→ "Checkpoint"), todos os `RobotPowerUp` (PoweredOff → "O.T sem bateria", PoweredOn → "O.T ligado"; ignora eventos nos primeiros 0.5 s) e todos os `Door` (OpenStateChanged → `DoorAnnounceRule.ShouldAnnounce(open, dist até à personagem controlada, porta no viewport da Camera.main)` → "Uma porta abriu").

- [ ] **Step 1:** implementar; compilar.
- [ ] **Step 2: Verificação manual** (depois da Task 5): passar num checkpoint → "Checkpoint"; alavanca do Nível 3 que abre a sala da bateria vista de longe → "Uma porta abriu"; placa do Nível 1 com a porta à frente → nada.
- [ ] **Step 3: Commit** `Add short on-screen game messages`

### Task 3: Painel da personagem

**Files:**
- Create: `Assets/Scripts/NotSoImportant/UI/CharacterStatusUI.cs`

**Interfaces:**
- Produces: `public class CharacterStatusUI : MonoBehaviour` — `[SerializeField] TMP_Text robLabel, otLabel; Color activeColor (branco), inactiveColor (cinzento 0.55 alpha)`. Encontra Rob e O.T por nome entre os `ControllableCharacter`; ouve `ControlChanged`, `FollowInput.FollowingChanged`, `RobotPowerUp.PoweredOn/Off`. Texto: `"ROB"`; `"O.T · a seguir" | "O.T · parado" | "O.T · sem bateria"` (sem bateria ganha a tudo). Personagem controlada a `activeColor` e com `"▶ "` à frente. Se faltar uma personagem, esconde a linha dela.

- [ ] **Step 1:** implementar; compilar.
- [ ] **Step 2: Verificação manual:** Tab troca o destaque; F alterna "a seguir"/"parado"; apagão → "sem bateria"; bateria posta → volta.
- [ ] **Step 3: Commit** `Add character status panel`

### Task 4: Realce do objeto em foco + prompt claro

**Files:**
- Create: `Assets/Shaders/InteractHighlight.shader`, `Assets/Materials/InteractHighlight.mat`, `Assets/Scripts/NotSoImportant/UI/InteractHighlighter.cs`
- Modify: `Assets/Scripts/NotSoImportant/UI/InteractionMessageUI.cs`

**Interfaces:**
- Shader `RobOT/InteractHighlight`: transparente aditivo (`Blend One One`, `ZWrite Off`, `ZTest LEqual`, Queue `Transparent+10`), fresnel `pow(1 - saturate(dot(N,V)), _RimPower)` × `_Color` × pulso `lerp(0.5,1,0.5+0.5*sin(_Time.y*_PulseSpeed))`; propriedades `_Color (0.3,0.9,1,1)`, `_RimPower 2.5`, `_PulseSpeed 4`. URP: `HLSLPROGRAM` com `Core.hlsl`.
- Produces: `public class InteractHighlighter : MonoBehaviour` — `[SerializeField] Material highlight;` ouve `FocusChanged` de todos os `PlayerInteractor` (como `InteractionMessageUI`, só o do dono atual conta); alvo = `(target as Component).gameObject`; renderers = `GetComponentsInChildren<Renderer>` desse GO, ou do pai se não houver nenhum; ignora `ParticleSystemRenderer`/`TrailRenderer`/`LineRenderer`. Acrescenta o material ao fim de `sharedMaterials` e repõe o array original ao perder o foco, ao mudar de alvo, em `OnDisable` e se o renderer já foi destruído (verificar `!= null`).
- Modify `InteractionMessageUI.Show/LateUpdate`: `label.text = PromptFormat.Format(prompt, out bool blocked)`; `label.color = blocked ? blockedColor : normalColor` (`[SerializeField] Color normalColor = white, blockedColor = (1, 0.4, 0.4)`).

- [ ] **Step 1:** shader + material; implementar o highlighter; alterar `InteractionMessageUI`; compilar.
- [ ] **Step 2: Verificação manual:** aproximar de uma alavanca → brilha e o texto mostra "[E] Ligar alavanca"; disjuntor no escuro → texto a vermelho; apanhar a lanterna/bateria (objeto some) → sem erros na Console; trocar de personagem perto de duas alavancas → só uma brilha.
- [ ] **Step 3: Commit** `Highlight focused interactable and clarify interaction prompt`

### Task 5: Montar no Canvas.prefab

**Files:**
- Create: `Assets/Editor/SetupGameplayFeedbackUI.cs` (temporário; o utilizador apaga antes do commit)

**Interfaces:**
- Menu `RobOT/UI: montar feedback de jogo`: abre `Assets/Prefabs/General/Canvas.prefab` com `PrefabUtility.LoadPrefabContents`; cria (se não existirem) `CharacterStatus` (canto inferior esquerdo, ancorado (0,0), 2 `TMP_Text` 18 pt empilhados, + `CharacterStatusUI`), `GameMessage` (centro, y = 25% do ecrã, `TMP_Text` 22 pt centrado + `CanvasGroup` + `GameMessageFeed`), e `GameFeedbackHooks` + `InteractHighlighter` (com `InteractHighlight.mat`) no objeto raiz `Canvas`; grava com `SaveAsPrefabAsset`. Corrido duas vezes não duplica.

- [ ] **Step 1:** implementar; compilar (projeto de editor).
- [ ] **Step 2: Verificação manual:** correr o menu; abrir GrayMap e TestingGrounds → os objetos novos estão no Canvas; Play sem erros; fazer as verificações das Tasks 2–4.
- [ ] **Step 3: Commit** `Add gameplay feedback UI to the HUD canvas`
