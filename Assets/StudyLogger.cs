using UnityEngine;
using System.IO;
using System;

public class StudyLogger : MonoBehaviour
{
    private string filePath;

    void Awake() // Use Awake to ensure path is ready before StartSession calls it
    {
        // This saves to the public "Documents" folder instead of the hidden App Data folder
        string folderPath = "/sdcard/Documents/MyStudyLogs";

        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        // 2. Added a unique Participant ID or specific time to filename
        string fileName = "ParticipantLog_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".csv";
        filePath = Path.Combine(folderPath, fileName);

        if (!File.Exists(filePath))
        {
            File.WriteAllText(filePath, "Timestamp,Event,Details\n");
        }

        Debug.Log("Log file initialized at: " + filePath);
    }

    public void LogEvent(string eventName, string details)
    {
        if (string.IsNullOrEmpty(filePath)) return;

        string timestamp = DateTime.Now.ToString("HH:mm:ss");

        // Clean details: Remove any accidental newlines and wrap in quotes to protect the CSV structure
        string cleanDetails = details.Replace("\n", " ").Replace("\r", " ");
        string logLine = $"{timestamp},{eventName},\"{cleanDetails}\"\n";

        try
        {
            File.AppendAllText(filePath, logLine);
            Debug.Log("Logged: " + logLine);
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to write to log file: " + e.Message);
        }
    }
}