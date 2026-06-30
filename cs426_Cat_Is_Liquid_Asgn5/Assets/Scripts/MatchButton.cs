using UnityEngine;

public class MatchButton : MonoBehaviour
{
    public int matchID;
    public MatchingPuzzle puzzle;
    public Color normalColor = Color.gray;
    public Color selectedColor = Color.yellow;
    public Color solvedColor = Color.green;

    private Renderer objectRenderer;
    private bool isSolved;

    void Start()
    {
        objectRenderer = GetComponent<Renderer>();

        if (objectRenderer != null)
        {
            objectRenderer.material.color = normalColor;
        }
    }

    public void PressButton()
    {
        if (isSolved)
        {
            return;
        }

        if (puzzle != null)
        {
            puzzle.SelectButton(this);
        }
    }

    public void ShowSelected()
    {
        if (objectRenderer != null)
        {
            objectRenderer.material.color = selectedColor;
        }
    }

    public void ShowNormal()
    {
        if (!isSolved && objectRenderer != null)
        {
            objectRenderer.material.color = normalColor;
        }
    }

    public void SetSolved()
    {
        isSolved = true;

        if (objectRenderer != null)
        {
            objectRenderer.material.color = solvedColor;
        }
    }
}
