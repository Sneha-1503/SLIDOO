using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Slidoo
{
    public class MainMenuProfileUI : MonoBehaviour
    {
        public PlayerProfileUI profilePopup;
        public Button openButton;
        public RawImage avatar;
        public TMP_Text playerName, initials;
        private SaveManager saves;
        private string requestedUrl;
        private Texture2D photo;
        private UnityWebRequest request;
        private Coroutine download;
        private void Awake() => openButton.onClick.AddListener(() => { if (profilePopup != null) profilePopup.Open(null); });
        private void OnEnable() => StartCoroutine(Initialize());
        private IEnumerator Initialize()
        {
            while (SaveManager.Instance == null || SaveManager.Instance.Data == null) yield return null;
            saves = SaveManager.Instance; saves.OnDataSaved += Refresh; Refresh();
        }
        private void Refresh()
        {
            if (saves == null) return;
            string uid = saves.ActiveAccountId;
            var data = saves.Data.profile;
            string name = !string.IsNullOrWhiteSpace(data?.customName) ? data.customName
                : string.IsNullOrEmpty(uid) ? "Guest"
                : PlayerPrefs.GetString("SLIDOO_NAME_" + uid, "Player");
            playerName.richText = false; playerName.text = string.IsNullOrWhiteSpace(name) ? "Player" : name;
            initials.text = System.Globalization.StringInfo.GetNextTextElement(playerName.text).ToUpperInvariant();
            int index = data?.avatarIndex ?? -1;
            if (profilePopup != null) index = profilePopup.ResolveAvatarIndex(index);
            Texture2D preset = profilePopup != null && index >= 0 && index < profilePopup.avatarPresets.Length ? profilePopup.avatarPresets[index] : null;
            string url = preset != null || string.IsNullOrEmpty(uid) || profilePopup == null || !profilePopup.allowGoogleAvatar ? "" : PlayerPrefs.GetString("SLIDOO_PHOTO_" + uid, "");
            if (url != requestedUrl)
            {
                CancelPhoto(); requestedUrl = url;
                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https") download = StartCoroutine(LoadPhoto(url));
            }
            avatar.texture = preset != null ? preset : photo;
            avatar.color = avatar.texture != null ? Color.white : new Color(.96f,.72f,.3f);
            initials.gameObject.SetActive(avatar.texture == null);
        }
        private IEnumerator LoadPhoto(string url)
        {
            request = UnityWebRequestTexture.GetTexture(url); request.timeout = 10;
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success) photo = DownloadHandlerTexture.GetContent(request);
            request.Dispose(); request = null; download = null; Refresh();
        }
        private void CancelPhoto()
        {
            if (download != null) StopCoroutine(download); download = null;
            if (request != null) { request.Abort(); request.Dispose(); request = null; }
            if (photo != null) Destroy(photo); photo = null;
        }
        private void OnDisable()
        {
            StopAllCoroutines(); if (saves != null) saves.OnDataSaved -= Refresh;
            CancelPhoto(); requestedUrl = null;
        }
    }
}
