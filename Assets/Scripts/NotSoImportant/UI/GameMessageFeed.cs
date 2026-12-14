using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Mostra as mensagens do GameMessages uma de cada vez (fila): aparece, fica showTime segundos e
/// desaparece. A mesma mensagem não entra duas vezes na fila. Usa tempo real (funciona em pausa).
/// Vai no objeto do texto, com um CanvasGroup para o fade.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class GameMessageFeed : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private float showTime = 2f;
    [SerializeField] private float fadeTime = 0.3f;

    private readonly Queue<string> queue = new Queue<string>();
    private CanvasGroup group;
    private string current;
    private float timer; // tempo desde que a mensagem atual apareceu

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (label == null) label = GetComponent<TMP_Text>();
        group.alpha = 0f;
    }

    private void OnEnable() => GameMessages.Posted += Enqueue;
    private void OnDisable() => GameMessages.Posted -= Enqueue;

    private void Enqueue(string text)
    {
        if (text == current || queue.Contains(text)) return;
        queue.Enqueue(text);
    }

    private void Update()
    {
        if (current == null)
        {
            if (queue.Count == 0) return;
            current = queue.Dequeue();
            label.text = current;
            timer = 0f;
        }

        timer += Time.unscaledDeltaTime;
        float total = fadeTime + showTime + fadeTime;
        if (timer < fadeTime) group.alpha = timer / fadeTime;
        else if (timer < fadeTime + showTime) group.alpha = 1f;
        else if (timer < total) group.alpha = 1f - (timer - fadeTime - showTime) / fadeTime;
        else
        {
            group.alpha = 0f;
            current = null; // próxima mensagem no próximo frame
        }
    }
}
