using UnityEngine;

[CreateAssetMenu(fileName = "New Question", menuName = "Quiz/New Question")]
public class QuizQuestion : ScriptableObject 
{
    [TextArea(3, 5)]
    public string questionText;
    
    [Tooltip("Type the possible answers here (e.g., Element 0 is A, Element 1 is B)")]
    public string[] answers; 
    
    [Tooltip("The index of the correct answer (0 for the first answer, 1 for the second, etc.)")]
    public int correctAnswerIndex; 
    
    [Tooltip("0 = Easy, 1 = Medium, 2 = Hard")]
    [Range(0, 2)]
    public int difficultyLevel; 
}