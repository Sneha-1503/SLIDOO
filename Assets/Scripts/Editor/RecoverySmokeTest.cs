#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Slidoo;
[InitializeOnLoad]
public static class RecoverySmokeTest
{
    static readonly List<string> errors = new List<string>();
    static int step;
    static double next;
    static readonly string[] names={"menu","modes","levels","shop","cosmetics","spin","streak","challenges","collection","profile","achievements","easy","medium","hard","master","settings","controls","win"};
    static RecoverySmokeTest(){EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
    public static void Run(){
        SessionState.SetString("RecoveryCompany",PlayerSettings.companyName);SessionState.SetString("RecoveryProduct",PlayerSettings.productName);
        PlayerSettings.companyName="SLIDOO Recovery Tests";PlayerSettings.productName="Isolated Smoke Test";
        SessionState.SetBool("RecoverySmoke",true);SessionState.SetInt("RecoveryErrors",0);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");EditorApplication.EnterPlaymode();
    }
    static void Log(string message,string stack,LogType type){if(SessionState.GetBool("RecoverySmoke",false)&&(type==LogType.Exception||type==LogType.Error)){errors.Add(message+"\n"+stack);SessionState.SetInt("RecoveryErrors",SessionState.GetInt("RecoveryErrors",0)+1);}}
    static void Changed(PlayModeStateChange state){
        if(!SessionState.GetBool("RecoverySmoke",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){step=0;next=EditorApplication.timeSinceStartup+8;}
        if(state==PlayModeStateChange.EnteredEditMode){
            PlayerSettings.companyName=SessionState.GetString("RecoveryCompany","");PlayerSettings.productName=SessionState.GetString("RecoveryProduct","");
            SessionState.SetBool("RecoverySmoke",false);AssetDatabase.SaveAssets();
            EditorApplication.Exit(SessionState.GetInt("RecoveryErrors",0)>0?1:0);
        }
    }
    static T Find<T>() where T:UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
    static void Tick(){
        if(!SessionState.GetBool("RecoverySmoke",false)||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<next)return;
        next=EditorApplication.timeSinceStartup+2;
        if(step>=names.Length){File.WriteAllText("RecoveryEvidence/play-smoke.txt",$"Visited {step} screens/popup states. Errors: {SessionState.GetInt("RecoveryErrors",0)}\n"+string.Join("\n",errors));EditorApplication.ExitPlaymode();return;}
        try{
            var ui=UIManager.Instance;if(ui==null)throw new Exception("UIManager unavailable");
            if(step!=4&&step!=10)ui.HideAllPopups();
            switch(step){
            case 0:ui.ShowScreen(UIScreen.MainMenu);break;
            case 1:ui.ShowScreen(UIScreen.ModeSelect);break;
            case 2:ui.ShowLevelSelect(GameMode.Easy);break;
            case 3:ui.ShowEconomy();break;
            case 4:
                foreach(var shop in UnityEngine.Object.FindObjectsByType<EconomyPopupUI>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
                    var data=new SerializedObject(shop);if(!data.FindProperty("spinOnly").boolValue)(data.FindProperty("cosmeticsButton").objectReferenceValue as UnityEngine.UI.Button)?.onClick.Invoke();
                }break;
            case 5:ui.ShowDailySpin();break;
            case 6:ui.ShowDailyStreak();break;
            case 7:ui.ShowChallenges();break;
            case 8:ui.ShowCollection();break;
            case 9:Find<PlayerProfileUI>().Open(null);break;
            case 10:Find<PlayerProfileUI>().OpenAchievements();break;
            case 11:LevelController.Instance.LoadLevel(GameMode.Easy,0);break;
            case 12:LevelController.Instance.LoadLevel(GameMode.Medium,0);break;
            case 13:LevelController.Instance.LoadLevel(GameMode.Hard,0);break;
            case 14:LevelController.Instance.LoadLevel(GameMode.Master,0);break;
            case 15:ui.ShowGameplaySettings();break;
            case 16:ui.ShowGameplayControls();break;
            case 17:ui.ShowWinPopup(3,20,35,false);break;
            }
            Debug.Log("RECOVERY SMOKE: "+names[step]);
            ScreenCapture.CaptureScreenshot("RecoveryEvidence/smoke-"+names[step]+".png");
        }catch(Exception e){Debug.LogException(e);}
        step++;
    }
}
#endif
