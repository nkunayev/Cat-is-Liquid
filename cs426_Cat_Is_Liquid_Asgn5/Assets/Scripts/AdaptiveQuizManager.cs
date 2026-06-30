using UnityEngine;
using TMPro;
using System.Collections.Generic; // Added for Lists

public class AdaptiveQuizManager : MonoBehaviour
{
    [Header("UI Connections")]
    public TextMeshPro questionDisplay;
    public TextMeshPro[] answerDisplays;
    public Renderer boardRenderer;

    [Header("AI Question Database")]
    public List<QuizQuestion> allQuestions;

    [Header("Current AI Probabilities")]
    public float chanceForEasy = 0.34f;
    public float chanceForMedium = 0.33f;
    public float chanceForHard = 0.33f;

    [Header("Win Condition")]
    public int correctAnswersCount = 0;
    public int goalToUnlock = 4;
    public GameObject pinBlock;

    private QuizQuestion currentQuestion;

    void Start() 
    {
        ServeNextQuestion();
    }

    void ServeNextQuestion() 
    {
        if (allQuestions.Count == 0) return;

        //reset the board color to white for the new question
        boardRenderer.material.color = Color.white;

        // 1. Roll the dice for difficulty
        float roll = Random.value;
        int selectedDifficulty = 0;

        if (roll <= chanceForEasy) selectedDifficulty = 0;
        else if (roll <= chanceForEasy + chanceForMedium) selectedDifficulty = 1;
        else selectedDifficulty = 2;

        // 2. Find matching questions
        List<QuizQuestion> matchingQuestions = allQuestions.FindAll(q => q.difficultyLevel == selectedDifficulty);
        
        if (matchingQuestions.Count > 0)
        {
            // Pick a random question from that difficulty
            currentQuestion = matchingQuestions[Random.Range(0, matchingQuestions.Count)];
            
            // 3. Update the 3D Text Displays
            questionDisplay.text = currentQuestion.questionText;
            for (int i = 0; i < 4; i++) 
            {
                // Ensure we don't go out of bounds if a question has fewer than 4 answers
                if (i < currentQuestion.answers.Length)
                {
                    answerDisplays[i].text = currentQuestion.answers[i];
                    answerDisplays[i].gameObject.SetActive(true);
                }
                else
                {
                    answerDisplays[i].gameObject.SetActive(false);
                }
            }
        }
        else
        {
            questionDisplay.text = "Error: No questions found for Level " + selectedDifficulty;
        }
    }

    public void CheckAnswer(int index) 
    {
        bool isCorrect = (index == currentQuestion.correctAnswerIndex);

        if (isCorrect) 
        {
            boardRenderer.material.color = Color.green;
            correctAnswersCount++;
            AdjustProbabilities(true);
            
            // Check if we reached the goal
            if (correctAnswersCount >= goalToUnlock)
            {
                UnlockPinBlock();
            }
            else
            {
                // Only serve next if we haven't won yet
                Invoke(nameof(ServeNextQuestion), 1f);
            }
        } 
        else 
        {
            boardRenderer.material.color = Color.red;
            AdjustProbabilities(false);
            
            // Flash red, then reset to white so they can try again (or you can force next question)
            Invoke(nameof(ResetBoardColor), 0.5f);
        }
    }

    public int GetCurrentCorrectIndex() 
    {
        return currentQuestion != null ? currentQuestion.correctAnswerIndex : -1;
    }

    private void AdjustProbabilities(bool wasCorrect)
    {
        if (wasCorrect)
        {
            chanceForEasy -= 0.15f;
            chanceForMedium += 0.05f;
            chanceForHard += 0.10f;
        }
        else
        {
            chanceForEasy += 0.15f;
            chanceForMedium += 0.05f;
            chanceForHard -= 0.20f;
        }

        chanceForEasy = Mathf.Clamp(chanceForEasy, 0.05f, 0.80f);
        chanceForMedium = Mathf.Clamp(chanceForMedium, 0.05f, 0.80f);
        chanceForHard = Mathf.Clamp(chanceForHard, 0.05f, 0.80f);

        float total = chanceForEasy + chanceForMedium + chanceForHard;
        chanceForEasy /= total;
        chanceForMedium /= total;
        chanceForHard /= total;

        Debug.Log($"AI Probabilities Adjusted -> Easy: {chanceForEasy:F2}, Med: {chanceForMedium:F2}, Hard: {chanceForHard:F2}");
    }

    void ResetBoardColor() => boardRenderer.material.color = Color.white;

    void UnlockPinBlock()
    {
        if (pinBlock != null)
        {
            pinBlock.SetActive(true); 

            if (questionDisplay != null)
                questionDisplay.text = "Quiz Complete! PIN unlocked.";
        }
    }
}