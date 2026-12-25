using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public sealed class FriendManagerPanel : MonoBehaviour
    {
        public TMP_InputField input;
        public TMP_Text code, status, contact, position;
        public RawImage avatar;
        public GameObject rim, empty;
        public Button copy, share, send, previous, next, accept, reject, remove, cancel, refresh, back;

        public void DisplayContact(int index, int count, string state, string name, Texture portrait)
        {
            bool present = count > 0;
            empty.SetActive(!present);
            rim.SetActive(present);
            avatar.texture = present ? portrait : null;
            avatar.enabled = present && portrait != null;
            position.text = present ? $"{index + 1} / {count}     {state}" : "No friends or requests yet";
            contact.text = present ? name : "Share your code to invite a friend";
            previous.gameObject.SetActive(count > 1);
            next.gameObject.SetActive(count > 1);
        }
    }
}
