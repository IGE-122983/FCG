
using UnityEngine;
using System.Collections.Generic;

public class LSystemManager : MonoBehaviour
{
    private List<string> history = new List<string>();

    private int currentStep = 0;

    private string axiom = "n";

    private void Start()
    {
        history.Add(axiom);
    }

    public string GetCurrentWord()
    {
        return history[currentStep];
    }

    public int GetCurrentStep()
    {
        return currentStep;
    }

    public void NextStep()
    {
        string currentWord = history[currentStep];

        string nextWord = Rewrite(currentWord);

        if (nextWord != currentWord)
        {
            history.Add(nextWord);
            currentStep++;
        }
    }

    public void PreviousStep()
    {
        if (currentStep > 0)
        {
            currentStep--;
        }
    }

    private string Rewrite(string word)
    {
        string result = "";

        foreach (char symbol in word)
        {
            switch (symbol)
            {
                case 'n':
                    result += "p d3";
                    break;

                case 'p':
                    result += "e D d2";
                    break;

                case 'd':
                    result += "D";
                    break;

                case 'D':
                    result += "M";
                    break;

                case 'M':
                    result += "N";
                    break;

                case 'N':
                    result += "P[l][l]";
                    break;

                default:
                    result += symbol;
                    break;
            }
        }

        return result;
    }
}
