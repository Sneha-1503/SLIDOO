using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Slidoo
{
    public class ProfileSettingsLinks : MonoBehaviour
    {
        public Button profileButton, privacyButton;
        public PlayerProfileUI profilePopup;
        public const string DefaultPrivacyPolicyUrl = "https://www.gauravgo.com/privacy_policy";
        [Tooltip("HTTPS privacy policy URL. Empty uses the GauravGo privacy policy.")]
        public string privacyPolicyUrl = DefaultPrivacyPolicyUrl;
        public TMP_Text message;
        private void Awake()
        {
            if (profileButton != null) profileButton.onClick.AddListener(() => { if (profilePopup != null) profilePopup.Open(gameObject); });
            if (privacyButton != null) privacyButton.onClick.AddListener(OpenPrivacyPolicy);
        }
        private void OnEnable() { if (message != null) message.text = ""; }
        public void OpenPrivacyPolicy()
        {
            string url = string.IsNullOrWhiteSpace(privacyPolicyUrl) ? DefaultPrivacyPolicyUrl : privacyPolicyUrl.Trim();
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || string.IsNullOrEmpty(uri.Host))
            { if (message != null) message.text = "Privacy policy link is not available yet."; return; }
            Application.OpenURL(uri.AbsoluteUri);
        }
    }
}
