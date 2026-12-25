using System;
using System.Linq;
using System.Reflection;
using Slidoo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ProfilePanelsValidation
{
    static void Check(bool ok,string label) { if(!ok) throw new Exception("Profile panel check failed: "+label); }
    public static void CheckAchievements()
    {
        if (!Application.isBatchMode) return;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var ui=Object.FindFirstObjectByType<PlayerProfileUI>(FindObjectsInactive.Include);
        ProfilePanelHierarchy.Install();
        ProfilePanelHierarchy.Install();
        var popup=ui.achievementsPopup;
        typeof(PlayerProfileUI).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,null);
        var board = (RectTransform)popup.transform.Find("Panel");
        var arrow = (RectTransform)ui.achievementsCloseButton.transform;
        Check(board.GetComponent<SocialPanelFit>() && arrow.anchorMin==Vector2.up &&
            arrow.anchoredPosition.x<110 && arrow.anchoredPosition.y>-110 &&
            ui.achievementsCloseButton.image.sprite, "Achievement Back arrow");
        popup.SetActive(true);
        ui.achievementsCloseButton.onClick.Invoke();
        Check(!popup.activeSelf, "Achievement Back closes popup");
        var root=new GameObject("Test Canvas",typeof(Canvas));
        root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        var canvas=(RectTransform)root.transform;
        board.SetParent(canvas,false);
        board.gameObject.SetActive(true);
        var fitter = board.GetComponent<SocialPanelFit>();
        fitter.SendMessage("OnEnable");
        foreach (var size in new[]{new Vector2(750,1334),new Vector2(1080,2400),new Vector2(1536,2048),new Vector2(1600,2560)})
        {
            canvas.sizeDelta=size;
            fitter.Fit();
            Canvas.ForceUpdateCanvases();
            Check(board.rect.width*board.localScale.x<=size.x && board.rect.height*board.localScale.y<=size.y,"Achievements fit "+size);
            var list=ui.achievementsScroll;
            list.verticalNormalizedPosition=0;
            Canvas.ForceUpdateCanvases();
            var last=ui.achievementCards.Last().rectTransform;
            var bottom=list.viewport.InverseTransformPoint(last.TransformPoint(last.rect.min));
            Check(Mathf.Abs(bottom.y-list.viewport.rect.yMin)<2,"Last achievement reachable "+size);
            list.verticalNormalizedPosition=1;
            foreach(var card in ui.achievementCards)
            {
                Check(card.transform.Find("Badge").GetComponent<Image>().sprite, "Badge sprite");
                foreach(var label in card.GetComponentsInChildren<TMPro.TMP_Text>())
                    Check(!label.isTextOverflowing,"Overflow "+label.text);
            }
            Debug.Log("ACHIEVEMENT CHECK "+size);
        }
    }

    public static void Run()
    {
        if (!Application.isBatchMode) return;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var ui=Object.FindFirstObjectByType<PlayerProfileUI>(FindObjectsInactive.Include);
        ProfilePanelHierarchy.Install();
        ProfilePanelHierarchy.Install();
        var popup = ui.achievementsPopup;
        bool active = popup.activeSelf, profile = ui.gameObject.activeSelf;
        ProfilePanelHierarchy.EditAchievements();
        Check(popup.activeInHierarchy && popup.name=="Achievements" && ui.achievementCards.Length==14,"Achievements visible");
        for (int i=0;i<14;i++)
            Check(ui.achievementCards[i].name.StartsWith($"{i+1:00} - ") && ui.achievementFills[i] &&
                ui.achievementProgressLabels[i], "Achievement "+i);
        ui.achievementCards[0].name="Manual edit";
        ProfilePanelHierarchy.Install();
        Check(ui.achievementCards[0].name=="Manual edit" && popup==ui.achievementsPopup,"Keep manual edits");
        ProfilePanelHierarchy.CloseAchievementsPreview();
        Check(active==popup.activeSelf && profile==ui.gameObject.activeSelf,"Restore preview");
        Debug.Log("Achievement hierarchy checks passed");
        var sceneStats=ui.leaderboardPopup.GetComponentInChildren<PlayerStatsPanel>(true);
        var sceneFriends=ui.friendPanel.GetComponentInChildren<FriendManagerPanel>(true);
        Check(sceneStats && sceneFriends, "Edit mode panels");
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        typeof(PlayerProfileUI).GetMethod("Awake",flags).Invoke(ui,null);
        var f=ui.friendPanel.GetComponentInChildren<FriendManagerPanel>(true);
        var stats=ui.leaderboardPopup.GetComponentInChildren<PlayerStatsPanel>(true);
        Check(f && stats && ui.friendInput==f.input && ui.onlineLeaderboardButton==stats.rankings,"prefab wiring");
        Check(stats==sceneStats && f==sceneFriends &&
            ui.leaderboardPopup.GetComponentsInChildren<PlayerStatsPanel>(true).Length==1 &&
            ui.friendPanel.GetComponentsInChildren<FriendManagerPanel>(true).Length==1, "Scene overrides reused");
        foreach(var back in new[]{stats.back,f.back})
        {
            var rect=(RectTransform)back.transform;
            Check(rect.anchorMin==Vector2.up && rect.anchoredPosition.x<115 && rect.anchoredPosition.y>-115 &&
                back.image.sprite && back.image.sprite.name.Contains("Dec 10"), "Top-left arrow");
        }
        var data=new GameSaveData();
        data.modes[0].levels[0].stars=3;
        stats.Display(data,"A Player With A Long Name",ui.avatarPresets[0]);
        Check(stats.stars.text=="3 / 360" && stats.levels.text=="1 / 120" && stats.points.text=="30 LP","stats values");
        ui.manageFriends.onClick.Invoke();
        Check(ui.friendPanel.activeSelf && f.empty.activeSelf && !f.accept.gameObject.activeSelf,"no contacts");
        f.input.text="123";
        f.send.onClick.Invoke();
        Check(f.status.text.Contains("10-character"),"invalid code");
        var entry=typeof(PlayerProfileUI).GetNestedType("RankingEntry",BindingFlags.NonPublic);
        var contacts=Array.CreateInstance(entry,3);
        for(int i=0;i<3;i++)
        {
            var e=Activator.CreateInstance(entry);
            entry.GetField("name").SetValue(e,"Sample user "+i);
            entry.GetField("status").SetValue(e,new[]{"incoming","sent","accepted"}[i]);
            contacts.SetValue(e,i);
        }
        typeof(PlayerProfileUI).GetField("contacts",flags).SetValue(ui,contacts);
        ui.manageFriends.onClick.Invoke();
        Check(f.accept.gameObject.activeSelf && f.reject.gameObject.activeSelf && f.avatar.enabled,"incoming");
        f.next.onClick.Invoke();
        Check(f.cancel.gameObject.activeSelf && !f.accept.gameObject.activeSelf,"sent");
        f.next.onClick.Invoke();
        Check(f.remove.gameObject.activeSelf && !f.cancel.gameObject.activeSelf,"accepted");
        f.previous.onClick.Invoke();
        Check(f.cancel.gameObject.activeSelf,"previous");
        f.back.onClick.Invoke();
        Check(!ui.friendPanel.activeSelf,"close");
        var root=new GameObject("Test Canvas",typeof(Canvas));
        root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        var canvas=(RectTransform)root.transform;
        foreach(var panel in new[]{stats.gameObject,f.gameObject})
        {
            panel.transform.SetParent(canvas,false);
            panel.SetActive(true);
            var fit=panel.GetComponent<SocialPanelFit>();
            fit.SendMessage("OnEnable");
            foreach(var size in new[]{new Vector2(750,1334),new Vector2(1080,2400),new Vector2(1536,2048),new Vector2(1600,2560),new Vector2(900,1950)})
            {
                canvas.sizeDelta=size;
                canvas.ForceUpdateRectTransforms();
                fit.SendMessage("LateUpdate");
                Canvas.ForceUpdateCanvases();
                var corners=new Vector3[4];
                foreach(var item in panel.GetComponentsInChildren<RectTransform>(true))
                {
                    item.GetWorldCorners(corners);
                    foreach(var corner in corners)
                    {
                        var v=canvas.InverseTransformPoint(corner);
                        Check(Math.Abs(v.x)<=size.x/2+1 && Math.Abs(v.y)<=size.y/2+1,item.name+" "+size);
                    }
                }
                Debug.Log("PROFILE CHECK "+panel.name+" "+size);
            }
        }
    }
}
