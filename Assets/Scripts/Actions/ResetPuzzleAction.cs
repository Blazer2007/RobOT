using UnityEngine;

/// <summary>
/// Ação: reinicia os puzzles de um PuzzleResetter (o mesmo que a tecla R usa).
/// As personagens ficam onde estão.
/// </summary>
public class ResetPuzzleAction : MonoBehaviour, IAction
{
    [SerializeField] private PuzzleResetter resetter;

    public void Execute(GameObject instigator)
    {
        if (resetter == null)
        {
            Debug.LogWarning($"{name}: sem PuzzleResetter.", this);
            return;
        }

        resetter.ResetPuzzle();
    }
}
