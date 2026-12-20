using UnityEditor;
using UnityEngine;

// Honor Boned > Demo Mode: tick it and press Play to run the scripted demo match. Untick for normal play. || Honor Boned > Demo Mode: 체크하고 Play 를 누르면 스크립트 데모 경기를 실행. 일반 플레이는 체크 해제.
// The flag lives in PlayerPrefs, so the scene file is not touched. || 플래그는 PlayerPrefs 에 저장되므로 씬 파일은 건드리지 않음.
public static class DemoModeMenu
{
    private const string MenuPath = "Honor Boned/Demo Mode";

    [MenuItem(MenuPath, false, 300)]
    static void Toggle()
    {
        bool on = PlayerPrefs.GetInt(DemoDirector.PrefKey, 0) == 1;
        PlayerPrefs.SetInt(DemoDirector.PrefKey, on ? 0 : 1);
        PlayerPrefs.Save();
        Debug.Log("Honor Boned Demo Mode: " + (on ? "OFF" : "ON"));
    }

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, PlayerPrefs.GetInt(DemoDirector.PrefKey, 0) == 1);
        return !EditorApplication.isPlaying;
    }
}
