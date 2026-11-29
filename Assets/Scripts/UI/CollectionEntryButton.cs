using UnityEngine;
using UnityEngine.UI;
namespace Slidoo
{
    [RequireComponent(typeof(Button))]
    public class CollectionEntryButton : MonoBehaviour
    {
        private void Start() => GetComponent<Button>().onClick.AddListener(() => UIManager.Instance.ShowCollection());
    }
}
