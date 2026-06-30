using UnityEngine;

public class MatchingPuzzle : MonoBehaviour
{
    public int totalMatchesNeeded = 2;
    public bool puzzleSolved;

    private MatchButton firstSelected;
    private MatchButton secondSelected;
    private int matchesFound;

    public void SelectButton(MatchButton button)
    {
        if (puzzleSolved)
        {
            return;
        }

        if (firstSelected == null)
        {
            firstSelected = button;
            firstSelected.ShowSelected();
            return;
        }

        if (secondSelected == null && button != firstSelected)
        {
            secondSelected = button;
            secondSelected.ShowSelected();
            CheckMatch();
        }
    }

    void CheckMatch()
    {
        if (firstSelected.matchID == secondSelected.matchID)
        {
            firstSelected.SetSolved();
            secondSelected.SetSolved();
            matchesFound++;

            if (matchesFound >= totalMatchesNeeded)
            {
                puzzleSolved = true;
                Debug.Log("Matching puzzle solved!");
            }
        }
        else
        {
            firstSelected.ShowNormal();
            secondSelected.ShowNormal();
        }

        firstSelected = null;
        secondSelected = null;
    }
}
