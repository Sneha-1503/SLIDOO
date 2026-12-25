using System;
using System.Linq;
using System.Reflection;
using Slidoo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
public static class LeaderboardLayoutValidation
{
    static void CheckHeight(RectTransform list, float expected)
    {
        if (Mathf.Abs(list.rect.height-expected)>1) throw new Exception("Unexpected list height "+list.rect.height);
    }
    public static void Run()
    {
        if (!Application.isBatchMode) return;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var ui=Object.FindFirstObjectByType<PlayerProfileUI>(FindObjectsInactive.Include);
        var go=new GameObject("Preview",typeof(Canvas));
        go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        var canvas=(RectTransform)go.transform;
        ui.rankingsPopup.transform.SetParent(canvas,false);
        ui.rankingsPopup.SetActive(true);
        var view=ui.rankingsPopup.GetComponentInChildren<LeaderboardView>(true);
        var markers = view.selected;
        foreach (var optional in new[] { null, Array.Empty<GameObject>(), new GameObject[3], markers })
        {
            view.selected = optional;
            for (int tab = 0; tab < 3; tab++)
            {
                view.Show(4, 100, true);
                view.Select(tab, ui.avatarPresets[0]);
                if (view.score.text != "-" || view.rank.text != "-" || !view.portrait.enabled)
                    throw new Exception("Tab change failed to reset leaderboard");
            }
        }
        view.Select(0,ui.avatarPresets[0]);
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        typeof(PlayerProfileUI).GetField("rankingsView",flags).SetValue(ui,view);
        typeof(PlayerProfileUI).GetField("rankingsRequest",flags).SetValue(ui,"preview");
        var rows=Enumerable.Range(1,15).Select(i=>"{\"name\":\""+(i==1?"ExtraLongPlayerName12345":"Player "+i)+"\",\"lp\":"+(16810-i)+",\"mine\":"+(i==5?"true":"false")+",\"id\":\"p"+i+"\",\"avatar\":"+(i%6)+"}");
        ui.OnLeaderboardResult("{\"request\":\"preview\",\"state\":\"ok\",\"joined\":true,\"rank\":5,\"best\":16805,\"rows\":["+string.Join(",",rows)+"]}");
        var scroll=ui.rankingsScroll;
        var cards=scroll.content.GetComponentsInChildren<LeaderboardRow>();
        if(cards.Length!=15 || view.score.text!="16,805 LP" || view.rank.text!="#5" ||
           cards[4].invite.gameObject.activeSelf || !cards[4].you.activeSelf || !cards[0].invite.gameObject.activeSelf ||
           !cards[0].medal.enabled || cards[3].medal.enabled || cards[0].points.text!="16,809 LP")
           throw new Exception("Bad ranking response view");
        foreach(var size in new[]{new Vector2(1080,2400),new Vector2(750,1334),new Vector2(1536,2048),new Vector2(1600,2560),new Vector2(900,1950)})
        {
            canvas.sizeDelta=size;
            canvas.ForceUpdateRectTransforms();
            if (size.x == 1080)
            {
                ui.rankingsPopup.SetActive(false);
                ui.rankingsPopup.SetActive(true);
            }
            else view.SendMessage("LateUpdate");
            canvas.ForceUpdateRectTransforms();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.verticalNormalizedPosition=1;
            Canvas.ForceUpdateCanvases();
            var p=(RectTransform)view.transform;
            var back=(RectTransform)ui.rankingsBackButton.transform;
            var backCorner=p.InverseTransformPoint(back.TransformPoint(back.rect.max));
            var inset=p.rect.max-(Vector2)backCorner;
            if (inset.x < -0.1f || inset.y < -0.1f || inset.x > back.rect.width || inset.y > back.rect.height)
                throw new Exception("Leaderboard Back must be at top right "+size);
            var corners=new Vector3[4];
            foreach(var item in new[]{p, (RectTransform)p.Find("Wooden Header"), (RectTransform)ui.rankingsBackButton.transform,
                (RectTransform)ui.rankingsRefreshButton.transform, scroll.viewport, (RectTransform)p.Find("Your Standing")})
            {
                item.GetWorldCorners(corners);
                foreach(var corner in corners)
                {
                    var local = canvas.InverseTransformPoint(corner);
                    if(Mathf.Abs(local.x)>size.x*.5f+1 || Mathf.Abs(local.y)>size.y*.5f+1)
                        throw new Exception(item.name+" outside "+size+" at "+local);
                }
            }
            if (p.rect.width*p.localScale.x < size.x*.85f) throw new Exception("Panel too narrow");
            var action = (RectTransform)cards[0].invite.transform;
            action.GetWorldCorners(corners);
            if(scroll.viewport.InverseTransformPoint(corners[2]).x>scroll.viewport.rect.xMax)
                throw new Exception("Add Friend clipped");
            if (size.x==1080) CheckHeight(scroll.viewport,764);
            if (size.x==1536) CheckHeight(scroll.viewport,500);
            bool aligned = false;
            foreach (var card in cards)
            {
                ((RectTransform)card.transform).GetWorldCorners(corners);
                float bottom = scroll.viewport.InverseTransformPoint(corners[0]).y;
                float gap = bottom - scroll.viewport.rect.yMin;
                if (gap >= -0.1f && gap <= 6) aligned = true;
            }
            if (!aligned) throw new Exception("Partial last row on open");
            Debug.Log("Leaderboard viewport "+scroll.viewport.rect.size);
            cards[0].playerName.ForceMeshUpdate();
            if(cards[0].playerName.textBounds.size.x>cards[0].playerName.rectTransform.rect.width+2) throw new Exception("Name overlaps");
            float before=view.score.transform.position.y;
            scroll.verticalNormalizedPosition=0;
            Canvas.ForceUpdateCanvases();
            if(Mathf.Abs(view.score.transform.position.y-before)>.1f || scroll.content.rect.height<=scroll.viewport.rect.height) throw new Exception("Scroll error");
            Debug.Log("LP CHECK passed "+size+" scale="+p.localScale+" rows="+cards.Length);
        }
    }
}
