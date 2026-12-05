using UnityEditor;
using UnityEngine;

public static class ResetProgress
{
    [MenuItem("YokaiBlast/Reset Progress")]
    private static void Reset()
    {
        PlayerPrefs.DeleteKey("YokaiBlast.PlayerProgress.v2");
        PlayerPrefs.Save();
        Debug.Log("Progress direset.");
    }
}