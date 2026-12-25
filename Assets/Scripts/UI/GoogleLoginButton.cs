using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    [RequireComponent(typeof(Button))]
    public class GoogleLoginButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text statusLabel;
        public string UserId { get; private set; }
        private Button button;
        private bool busy;
        private bool ignoreAuthResults;
        public static bool SignOutSession()
        {
            var saves = SaveManager.Instance;
            if (saves == null) return false;
            try
            {
                saves.SaveData();
#if UNITY_ANDROID && !UNITY_EDITOR
                using (var bridge = new AndroidJavaClass("com.slidoo.auth.SlidooGoogleAuth"))
                    if (!bridge.CallStatic<bool>("signOut")) return false;
#endif
            }
            catch (Exception) { return false; }
            foreach (var login in FindObjectsByType<GoogleLoginButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                login.ignoreAuthResults = true;
                login.StopAllCoroutines();
                login.UserId = "";
                login.busy = false;
                if (login.button != null) login.button.interactable = true;
                login.Show("");
            }
            PlayGamesService.Instance?.Disconnect();
            saves.SwitchToGuest();
            promptShown = false;
            return true;
        }
        [SerializeField] private GameObject loginPrompt;
        [SerializeField] private Button guestButton;
        private static bool promptShown;
        public static void ShowStartupPrompt(Transform mainMenu)
        {
            if (promptShown || mainMenu == null) return;
            promptShown=true;
            var existing = mainMenu.Find("GoogleSignInPrompt");
            var prompt = existing != null ? existing.gameObject : CreateEditablePrompt(mainMenu);
            prompt.transform.SetAsLastSibling();
            prompt.SetActive(true);
        }

        public static GameObject CreateEditablePrompt(Transform mainMenu)
        {
            var existing = mainMenu.Find("GoogleSignInPrompt");
            if (existing != null) return existing.gameObject;
            var root = new GameObject("GoogleSignInPrompt",typeof(RectTransform),typeof(Image));
            root.SetActive(false); root.transform.SetParent(mainMenu,false);
            var rootRect=(RectTransform)root.transform; rootRect.anchorMin=Vector2.zero;rootRect.anchorMax=Vector2.one;rootRect.offsetMin=rootRect.offsetMax=Vector2.zero;
            root.GetComponent<Image>().color=new Color(0,0,0,.75f);
            var panel = new GameObject("Panel",typeof(RectTransform),typeof(Image));panel.transform.SetParent(root.transform,false);
            var rect=(RectTransform)panel.transform;rect.anchorMin=new Vector2(.08f,.28f);rect.anchorMax=new Vector2(.92f,.72f);rect.offsetMin=rect.offsetMax=Vector2.zero;
            panel.GetComponent<Image>().color=new Color(.97f,.9f,.74f);
            MakeLabel(panel.transform,"Welcome to SLIDOO",.76f,.94f).name="Title";
            var signIn=MakeButton(panel.transform,"Sign in with Google",.35f,.65f);
            signIn.name="Btn_GoogleSignIn";
            var controller=signIn.gameObject.AddComponent<GoogleLoginButton>();controller.loginPrompt=root;
            var guest=MakeButton(panel.transform,"Continue as Guest",.07f,.27f);
            guest.name="Btn_Guest";
            controller.guestButton=guest;
            controller.statusLabel=MakeLabel(panel.transform,"",.65f,.76f);
            controller.statusLabel.name="Status";
            return root;
        }
        private static TMP_Text MakeLabel(Transform parent,string text,float bottom,float top)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);
            var label=go.GetComponent<TextMeshProUGUI>();label.text=text;label.color=new Color(.25f,.12f,.04f);label.alignment=TextAlignmentOptions.Center;label.enableAutoSizing=true;label.fontSizeMin=14;label.fontSizeMax=40;label.raycastTarget=false;
            label.rectTransform.anchorMin=new Vector2(.06f,bottom);label.rectTransform.anchorMax=new Vector2(.94f,top);label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            return label;
        }
        private static Button MakeButton(Transform parent,string text,float bottom,float top)
        {
            var go=new GameObject("Button",typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;rect.anchorMin=new Vector2(.08f,bottom);rect.anchorMax=new Vector2(.92f,top);rect.offsetMin=rect.offsetMax=Vector2.zero;
            go.GetComponent<Image>().color=Color.white;MakeLabel(go.transform,text,0,1);return go.GetComponent<Button>();
        }
        [Serializable] private class Result { public string state; public string uid; public string displayName; public string photoUrl; public string email; }
        private void Awake()
        {
            // Native callbacks need an unambiguous Unity target.
            gameObject.name = "GoogleLogin_" + GetInstanceID();
            button=GetComponent<Button>(); button.onClick.AddListener(SignIn);
            if(statusLabel==null)statusLabel=GetComponentInChildren<TMP_Text>(true);
            if (guestButton != null) guestButton.onClick.AddListener(ContinueAsGuest);
        }
        private void ContinueAsGuest()
        {
            if (busy || SaveManager.Instance == null) return;
            if (!string.IsNullOrEmpty(SaveManager.Instance.ActiveAccountId) && !SignOutSession())
            {
                Show("Could not switch to Guest. Please try again.");
                return;
            }
            // Ignore a late startup callback after the player chooses Guest.
            ignoreAuthResults = true;
            StopAllCoroutines();
            if (loginPrompt != null) loginPrompt.SetActive(false);
        }
        private void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using(var bridge=new AndroidJavaClass("com.slidoo.auth.SlidooGoogleAuth")) bridge.CallStatic("currentUser",gameObject.name); }
            catch(Exception) { Show("Google sign-in needs an Android build with resolved dependencies."); }
#endif
        }
        public void SignIn()
        {
            if(busy)return;
            ignoreAuthResults = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            busy=true;button.interactable=false;Show("Signing in...");
            try { using(var bridge=new AndroidJavaClass("com.slidoo.auth.SlidooGoogleAuth"))bridge.CallStatic("signIn",gameObject.name); }
            catch(Exception) { busy=false;button.interactable=true;Show("Google sign-in is unavailable."); }
#else
            Show("Google sign-in is available in the Android app.");
#endif
        }
        [UnityEngine.Scripting.Preserve]
        public void OnGoogleAuthResult(string json)
        {
            if (ignoreAuthResults) return;
            busy=false;button.interactable=true;
            var result=JsonUtility.FromJson<Result>(json);
            UserId=result.uid;
            if (!string.IsNullOrEmpty(result.uid))
            {
                PlayerPrefs.SetString("SLIDOO_NAME_" + result.uid, result.displayName ?? "");
                PlayerPrefs.SetString("SLIDOO_EMAIL_" + result.uid, result.email ?? "");
                PlayerPrefs.SetString("SLIDOO_PHOTO_" + result.uid, result.photoUrl ?? "");
                PlayerPrefs.Save();
                StartCoroutine(BindAccountWhenReady(result.uid));
            }
            Show(string.IsNullOrEmpty(result.uid)?result.state:"Signed in" + (string.IsNullOrEmpty(result.displayName)?"":": "+result.displayName));

        }
        private void Show(string text)
        {
            if (statusLabel == null) return;
            // The prompt already has a labelled sign-in button.
            statusLabel.text = loginPrompt && text == "Sign in with Google" ? "" : text;
        }
        private System.Collections.IEnumerator BindAccountWhenReady(string uid)
        {
            while (SaveManager.Instance == null || SaveManager.Instance.Data == null) yield return null;
            SaveManager.Instance.BindAuthenticatedAccount(uid);
            var cloud = SaveManager.Instance.GetComponent<CloudSaveSync>();
            if (cloud != null) cloud.Authenticate(uid);
            PlayGamesService.Ensure().BindAccount(uid);
            if (loginPrompt != null) loginPrompt.SetActive(false);
        }
    }
}
