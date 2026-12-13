using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class WriteToFileManager:Manager<WriteToFileManager>
{
    private List<string> str = new List<string>();
    private string path;
    public void CreatePath(string pathStr)
    {
        str.Clear();
        path = Application.dataPath + "/"+pathStr+".docx";
    }
    public void WriteTextToFile(string content)
    {
        str.Add(content+"\n");
    }
    public string FormatTextInRed(string text)
    {
        return "<color=red>" + text + "</color>";
    }
    public void OutPut()
    {
        // Open the file, or create it if it doesn't exist
        // StreamWriter writer = new StreamWriter(path, false);
        // foreach (var content in str)
        // {
        //     writer.Write(content);
        // }
        // writer.Close();
        // Debug.Log("Text written to file successfully.");


        DocxSaver.SaveAsDocx(str, path);
    }
    
}