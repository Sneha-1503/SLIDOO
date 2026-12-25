using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class CollectionCardUI : MonoBehaviour
	{
		[SerializeField]
		[Range(0f, 29f)]
		private int levelIndex;

		[SerializeField]
		private RawImage picture;

		[SerializeField]
		private TMP_Text caption;

		[SerializeField]
		private GameObject lockedOverlay;

		[SerializeField]
		private Material collectionMaterial;

		private Material instanceMaterial;
		private bool loaded;

		internal System.Collections.IEnumerator LoadPicture()
		{
			if (loaded) yield break;
			var request = Resources.LoadAsync<Texture2D>(CollectionProgress.ImagePath(levelIndex));
			yield return request;
			if (!picture || !(request.asset is Texture2D texture)) yield break;
			picture.texture = texture;
			loaded = true;
			picture.enabled = true;
		}

		internal bool NeedsPicture => !loaded;

		public void Refresh(GameSaveData save)
		{
			if (instanceMaterial == null)
			{
				instanceMaterial = new Material(collectionMaterial);
				picture.material = instanceMaterial;
				picture.enabled = false;
			}
			int num = CollectionProgress.CompletedModes(save, levelIndex);
			Vector4 zero = Vector4.zero;
			for (int i = 0; i < 4; i++)
			{
				zero[i] = (CollectionProgress.IsColored(save, levelIndex, i) ? 1 : 0);
			}
			instanceMaterial.SetVector("_ColoredQuarters", zero);
			picture.color = ((num == 0) ? new Color(0.45f, 0.45f, 0.45f, 1f) : Color.white);
			lockedOverlay.SetActive(num == 0);
			caption.text = $"Image {levelIndex + 1}   {num}/4";
		}

		private void OnDestroy()
		{
			if (instanceMaterial != null)
			{
				Object.Destroy(instanceMaterial);
			}
		}
	}
}
