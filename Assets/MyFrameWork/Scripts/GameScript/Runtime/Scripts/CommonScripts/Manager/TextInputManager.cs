using System;
using System.Collections.Generic;
using UnityEngine.UI;

public class TextInputManager:Manager<TextInputManager>
{
    private Dictionary<string, string> text;
    private const string tbName = "designation";
    private void Start()
    {
        text = new Dictionary<string, string>();
        
    }

    public string GetText(string designation)
    {
        return text.GetValueOrDefault(designation, "");
    }
}