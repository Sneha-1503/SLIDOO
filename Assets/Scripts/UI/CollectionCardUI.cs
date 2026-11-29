using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public class CollectionCardUI : MonoBehaviour
    {
        [SerializeField, Range(0,29)] private int levelIndex;
        [SerializeField] private RawImage picture;
        [SerializeField] private TMP_Text caption;
        [SerializeField] private GameObject lockedOverlay;
        [SerializeField] private Material collectionMaterial;
        private Material instanceMaterial;

        public void Refresh(GameSaveData save)
        {
            if (instanceMaterial == null)
            {
                instanceMaterial = new Material(collectionMaterial);
                picture.material = instanceMaterial;
                picture.texture = Resources.Load<Texture2D>(CollectionProgress.ImagePath(levelIndex));
            }
            int count = CollectionProgress.CompletedModes(save, levelIndex);
            var quarters = Vector4.zero;
            for (int mode = 0; mode < 4; mode++)
                quarters[mode] = CollectionProgress.IsColored(save, levelIndex, mode) ? 1 : 0;
            instanceMaterial.SetVector("_ColoredQuarters", quarters);
            picture.color = count == 0 ? new Color(.45f,.45f,.45f,1) : Color.white;
            lockedOverlay.SetActive(count == 0);
            caption.text = $"Image {levelIndex + 1}   {count}/4";
        }

        private void OnDestroy()
        {
            if (instanceMaterial != null) Destroy(instanceMaterial);
        }
    }
}
